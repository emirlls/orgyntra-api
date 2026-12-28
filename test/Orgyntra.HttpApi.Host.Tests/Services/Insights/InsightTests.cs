using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Orgyntra.BackgroundWork;
using Orgyntra.DomainServices.Insights;
using Orgyntra.DomainServices.Responses;
using Orgyntra.Entities.CommentTopics;
using Orgyntra.Entities.PendingResponses;
using Orgyntra.Entities.Surveys;
using Orgyntra.EntityFrameworkCore;
using Orgyntra.Enums.Companies;
using Orgyntra.Enums.Surveys;
using Orgyntra.Infrastructure;
using Orgyntra.Repositories.SurveyComments;
using Orgyntra.Repositories.Surveys;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EntityFrameworkCore;
using Xunit;

namespace Orgyntra.Services.Insights;

public class InsightTests(ApiFactory api) : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private static readonly string[] Meetings = ["Toplantı çok.", "Toplantılar uzun.", "Her gün toplantı."];

    /// <summary>The model is shared by the class; and what other tests left waiting must not be analysed in this one.</summary>
    public async Task InitializeAsync()
    {
        api.Model.IsDown = false;
        await RunNightAsync();
        api.Model.Classified.Clear();
        api.Model.Summary = new TestInsightModel().Summary;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task RunNightAsync(Func<bool>? isTimeLeft = null)
    {
        using var scope = api.Services.CreateScope();
        await NightlyAnalyzer.AnalyzeDueAsync(scope.ServiceProvider, isTimeLeft ?? (() => true));
    }

    private static async Task<JsonElement> OkAsync(Task<HttpResponseMessage> request)
    {
        var response = await request;
        var body = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue(body);
        return body.Length == 0 ? default : JsonDocument.Parse(body).RootElement;
    }

    private async Task<HttpClient> HireAsync(TestCompany company, CompanyRole role)
    {
        var person = await api.OpenCompanyAsync();
        await api.AddMemberAsync(company.Id, person.AdminId, role);
        return await api.SignInAsync(person.AdminEmail, company.Id);
    }

    /// <summary>A closed survey with three written questions.</summary>
    /// <param name="people">What each person wrote to the questions, in their order.</param>
    private async Task<(TestCompany Company, HttpClient Admin, Guid Id)> CloseAsync(params string[][] people)
    {
        var company = await api.OpenCompanyAsync();
        var admin = await api.SignInAsync(company.AdminEmail, company.Id);
        var id = await api.InsideAsync(async services =>
        {
            var now = DateTime.UtcNow;
            var survey = new Survey(Guid.NewGuid(), company.Id, "Nabız", now);
            survey.Describe("Nabız", null, now.AddDays(1));
            survey.SetQuestions(Enumerable.Range(1, 3).Select(i => new NewQuestion(QuestionKind.Text, null, $"Soru {i}", false, [])), Guid.NewGuid);
            survey.RenewInviteCode();
            await services.GetRequiredService<ISurveyRepository>().InsertAsync(survey);
            return survey.Id;
        }, company.Id);
        await OkAsync(admin.PostAsync($"/api/app/surveys/{id}/publish", null));
        await api.InsideAsync(async services =>
        {
            var survey = await services.GetRequiredService<ISurveyRepository>().GetAsync(id);
            foreach (var (texts, index) in people.Select((texts, index) => (texts, index)))
            {
                await services.GetRequiredService<ResponseDesk>().AnswerAsync(survey, $"person-{index}", null,
                    texts.Select((text, i) => new GivenAnswer(survey.Questions[i].Id, null, [], text)).ToList());
            }

            return true;
        }, company.Id);
        await OkAsync(admin.PostAsync($"/api/app/surveys/{id}/close", null));
        return (company, admin, id);
    }

    private static Task<JsonElement> ReviewAsync(HttpClient client, Guid id) => OkAsync(client.GetAsync($"/api/app/surveys/{id}/themes"));

    private static Task<JsonElement> ReportAsync(HttpClient client, Guid id) => OkAsync(client.GetAsync($"/api/app/reports/{id}"));

    [Fact]
    public async Task A_theme_is_seen_in_the_report_only_after_a_person_has_published_it()
    {
        var (company, admin, id) = await CloseAsync([.. Meetings.Select(t => new[] { t }), ["Yemekler güzel."]]);
        (await ReportAsync(admin, id)).GetProperty("analysis").GetString().ShouldBe("Waiting");
        await RunNightAsync();

        var viewer = await HireAsync(company, CompanyRole.ReportViewer);
        var report = await ReportAsync(viewer, id);
        report.GetProperty("analysis").GetString().ShouldBe("Completed");
        report.GetProperty("themes").GetArrayLength().ShouldBe(0);
        report.GetProperty("themesToReview").GetInt32().ShouldBe(0);
        (await ReportAsync(admin, id)).GetProperty("themesToReview").GetInt32().ShouldBe(1);
        (await OkAsync(admin.GetAsync("/api/app/reports"))).GetProperty("items")[0].GetProperty("themesToReview").GetInt32().ShouldBe(1);

        var draft = (await ReviewAsync(admin, id)).GetProperty("themes")[0];
        draft.GetProperty("topic").GetString().ShouldBe("Workload");
        draft.GetProperty("sentiment").GetString().ShouldBe("Negative");
        draft.GetProperty("commentCount").GetInt32().ShouldBe(3);
        draft.GetProperty("status").GetString().ShouldBe("Draft");

        var theme = draft.GetProperty("id").GetGuid();
        (await admin.PostAsJsonAsync($"/api/app/themes/{theme}/publish", new { title = "", summary = "x" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        await OkAsync(admin.PostAsJsonAsync($"/api/app/themes/{theme}/publish", new { title = "Toplantılar", summary = "Düzeltilmiş özet." }));
        var shown = (await ReportAsync(viewer, id)).GetProperty("themes")[0];
        shown.GetProperty("title").GetString().ShouldBe("Toplantılar");
        shown.GetProperty("summary").GetString().ShouldBe("Düzeltilmiş özet.");
        (await ReportAsync(admin, id)).GetProperty("themesToReview").GetInt32().ShouldBe(0);

        await OkAsync(admin.PostAsync($"/api/app/themes/{theme}/reject", null));
        (await ReportAsync(viewer, id)).GetProperty("themes").GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task Only_reviewers_of_the_same_company_reach_the_drafts()
    {
        var (company, admin, id) = await CloseAsync([.. Meetings.Select(t => new[] { t })]);
        await RunNightAsync();
        var theme = (await ReviewAsync(admin, id)).GetProperty("themes")[0].GetProperty("id").GetGuid();
        var other = await api.OpenCompanyAsync();
        foreach (var (client, status) in new[]
                 {
                     (await HireAsync(company, CompanyRole.ReportViewer), HttpStatusCode.Forbidden),
                     (await HireAsync(company, CompanyRole.Employee), HttpStatusCode.Forbidden),
                     (await api.SignInAsync(other.AdminEmail, other.Id), HttpStatusCode.NotFound)
                 })
        {
            (await client.GetAsync($"/api/app/surveys/{id}/themes")).StatusCode.ShouldBe(status);
            (await client.PostAsJsonAsync($"/api/app/themes/{theme}/publish", new { title = "a", summary = "b" })).StatusCode.ShouldBe(status);
            (await client.PostAsync($"/api/app/themes/{theme}/reject", null)).StatusCode.ShouldBe(status);
            (await client.PostAsync($"/api/app/surveys/{id}/analysis/restart", null)).StatusCode.ShouldBe(status);
        }

        (await ReviewAsync(await HireAsync(company, CompanyRole.PeopleOps), id)).GetProperty("themes").GetArrayLength().ShouldBe(1);
    }

    [Fact]
    public async Task Three_answers_of_one_person_make_no_theme()
    {
        var (_, admin, id) = await CloseAsync(Meetings);
        await RunNightAsync();
        api.Model.Classified.Count.ShouldBe(3);
        var review = await ReviewAsync(admin, id);
        review.GetProperty("analysis").GetString().ShouldBe("Completed");
        review.GetProperty("themes").GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task A_draft_that_names_a_member_is_thrown_away()
    {
        api.Model.Summary = "Çalışanlar Ayşe'nin toplantılarından söz ediyor.";
        var (_, admin, id) = await CloseAsync([.. Meetings.Select(t => new[] { t })]);
        await RunNightAsync();
        (await ReviewAsync(admin, id)).GetProperty("themes").GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task A_night_that_is_too_short_goes_on_the_next_one()
    {
        var (_, admin, id) = await CloseAsync([.. Meetings.Select(t => new[] { t })]);
        await RunNightAsync(() => api.Model.Classified.Count < 2);
        (await ReviewAsync(admin, id)).GetProperty("analysis").GetString().ShouldBe("Waiting");

        await RunNightAsync();
        api.Model.Classified.Order().ShouldBe(Meetings.Order());
        (await ReviewAsync(admin, id)).GetProperty("themes").GetArrayLength().ShouldBe(1);
    }

    [Fact]
    public async Task After_three_failures_it_waits_for_a_person_and_the_report_is_there_all_along()
    {
        var (company, admin, id) = await CloseAsync([.. Meetings.Select(t => new[] { t })]);
        (await admin.PostAsync($"/api/app/surveys/{id}/analysis/restart", null)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        api.Model.IsDown = true;
        for (var attempt = 0; attempt < 3; attempt++)
        {
            await api.InsideAsync(async services =>
            {
                await services.GetRequiredService<AnalysisDesk>().AnalyzeAsync(id, () => true);
                return true;
            }, company.Id);
        }

        (await ReportAsync(admin, id)).GetProperty("analysis").GetString().ShouldBe("Failed");
        api.Model.IsDown = false;
        await OkAsync(admin.PostAsync($"/api/app/surveys/{id}/analysis/restart", null));
        await RunNightAsync();
        (await ReviewAsync(admin, id)).GetProperty("themes").GetArrayLength().ShouldBe(1);
    }

    [Fact]
    public async Task Without_written_answers_there_is_nothing_to_analyse()
    {
        var (_, admin, id) = await CloseAsync();
        (await ReportAsync(admin, id)).GetProperty("analysis").ValueKind.ShouldBe(JsonValueKind.Null);
        (await admin.GetAsync($"/api/app/surveys/{id}/themes")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Written_answers_go_after_ninety_days_and_their_themes_stay()
    {
        var (company, admin, id) = await CloseAsync([.. Meetings.Select(t => new[] { t })]);
        await RunNightAsync();
        (await CountAsync()).ShouldBe((3, 3));
        await CleanAsync();
        (await CountAsync()).ShouldBe((3, 3));

        await api.InsideAsync(async services =>
        {
            var database = await services.GetRequiredService<IDbContextProvider<OrgyntraDbContext>>().GetDbContextAsync();
            var survey = await database.Surveys.FindAsync(id);
            database.Entry(survey!).Property(s => s.EndsAt).CurrentValue = DateTime.UtcNow.AddDays(-91);
            return await database.SaveChangesAsync();
        }, company.Id);
        await CleanAsync();
        (await CountAsync()).ShouldBe((0, 0));
        (await ReviewAsync(admin, id)).GetProperty("themes").GetArrayLength().ShouldBe(1);

        async Task CleanAsync()
        {
            using var scope = api.Services.CreateScope();
            await OldCommentCleaner.CleanAsync(scope.ServiceProvider);
        }

        Task<(int, int)> CountAsync() => api.InsideAsync(async services => (
            await services.GetRequiredService<ISurveyCommentRepository>().CountAsync(c => c.SurveyId == id),
            await services.GetRequiredService<IRepository<CommentTopic, Guid>>().CountAsync(t => t.SurveyId == id)), company.Id);
    }
}

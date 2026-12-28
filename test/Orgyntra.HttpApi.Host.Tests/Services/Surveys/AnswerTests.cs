using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Orgyntra.DomainServices.Participation;
using Orgyntra.Entities.PendingResponses;
using Orgyntra.Entities.SurveyResults;
using Orgyntra.Entities.SurveySecrets;
using Orgyntra.Enums.Companies;
using Orgyntra.Infrastructure;
using Orgyntra.Repositories.CompanyMembers;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Orgyntra.Services.Surveys;

public class AnswerTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private sealed record Person(string Email, Guid UserId, Guid MemberId, HttpClient Client);

    private static async Task<JsonElement> OkAsync(Task<HttpResponseMessage> request)
    {
        var response = await request;
        var body = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue(body);
        return body.Length == 0 ? default : JsonDocument.Parse(body).RootElement;
    }

    private async Task<Person> HireAsync(TestCompany company, Guid? departmentId = null)
    {
        var person = await api.OpenCompanyAsync();
        var member = await api.AddMemberAsync(company.Id, person.AdminId, CompanyRole.Employee);
        if (departmentId is not null)
        {
            await api.InsideAsync(async s =>
            {
                var members = s.GetRequiredService<ICompanyMemberRepository>();
                var hired = await members.GetAsync(member.Id);
                hired.MoveTo(departmentId);
                return await members.UpdateAsync(hired);
            }, company.Id);
        }

        return new Person(person.AdminEmail, person.AdminId, member.Id, await api.SignInAsync(person.AdminEmail, company.Id));
    }

    /// <summary>A published survey for the whole company: a scale, a choice of several and a written answer.</summary>
    private async Task<(TestCompany Company, HttpClient Admin, Guid Id)> PublishAsync()
    {
        var company = await api.OpenCompanyAsync();
        var admin = await api.SignInAsync(company.AdminEmail, company.Id);
        var survey = await OkAsync(admin.PostAsJsonAsync("/api/app/surveys", new { title = "Nabız" }));
        var id = survey.GetProperty("id").GetGuid();
        object[] questions =
        [
            new { kind = "Scale", topic = "Workload", text = "İş yüküm uygun.", isRequired = true, options = Array.Empty<string>() },
            new { kind = "MultipleChoice", text = "Neler eksik?", isRequired = false, options = new[] { "Donanım", "Yazılım", "Zaman" } },
            new { kind = "Text", text = "Ne değişsin?", isRequired = false, options = Array.Empty<string>() }
        ];
        await OkAsync(admin.PutAsJsonAsync($"/api/app/surveys/{id}", new
        {
            title = "Nabız", endsAt = DateTime.UtcNow.AddDays(3), questions, concurrencyStamp = survey.GetProperty("concurrencyStamp").GetString()
        }));
        await OkAsync(admin.PostAsJsonAsync($"/api/app/surveys/{id}/invitees", new { everyone = true }));
        await OkAsync(admin.PostAsync($"/api/app/surveys/{id}/publish", null));
        return (company, admin, id);
    }

    private static Task<JsonElement> OpenAsync(HttpClient client, Guid id) => client.GetFromJsonAsync<JsonElement>($"/api/app/my-surveys/{id}");

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, Guid id, params object[] answers)
        => client.PutAsJsonAsync($"/api/app/my-surveys/{id}/answers", new { answers });

    private static async Task<HttpResponseMessage> AnswerAsync(HttpClient client, Guid id, int score, string? text = null, params int[] options)
    {
        var questions = (await OpenAsync(client, id)).GetProperty("questions");
        return await SendAsync(client, id,
            new { questionId = questions[0].GetProperty("id").GetGuid(), number = score },
            new { questionId = questions[1].GetProperty("id").GetGuid(), optionIds = options.Select(o => questions[1].GetProperty("options")[o].GetProperty("id").GetGuid()) },
            new { questionId = questions[2].GetProperty("id").GetGuid(), text });
    }

    private Task<List<T>> RowsAsync<T>(Guid companyId) where T : class, Volo.Abp.Domain.Entities.IEntity<Guid>
        => api.InsideAsync(s => s.GetRequiredService<IRepository<T, Guid>>().GetListAsync(), companyId);

    [Fact]
    public async Task Someone_answers_once_and_can_change_the_answers()
    {
        var (company, admin, id) = await PublishAsync();
        var person = await HireAsync(company);
        (await OpenAsync(person.Client, id)).GetProperty("hasAnswered").GetBoolean().ShouldBeFalse();

        await OkAsync(AnswerAsync(person.Client, id, 2, "Toplantılar azalsın", 0, 2));
        await OkAsync(AnswerAsync(person.Client, id, 4, "Toplantılar bitsin", 1));

        var mine = await OpenAsync(person.Client, id);
        mine.GetProperty("hasAnswered").GetBoolean().ShouldBeTrue();
        var answers = mine.GetProperty("answers");
        answers[0].GetProperty("number").GetInt32().ShouldBe(4);
        answers[1].GetProperty("optionIds").GetArrayLength().ShouldBe(1);
        answers[2].GetProperty("text").GetString().ShouldBe("Toplantılar bitsin");
        (await RowsAsync<PendingResponse>(company.Id)).Count.ShouldBe(1);
        (await admin.GetFromJsonAsync<JsonElement>($"/api/app/surveys/{id}/invitees")).GetProperty("responseCount").GetInt32().ShouldBe(1);
        (await person.Client.GetFromJsonAsync<JsonElement>("/api/app/my-surveys")).GetProperty("items")[0].GetProperty("hasAnswered").GetBoolean().ShouldBeTrue();
        // The administrator sees own answers there, which are none.
        (await OpenAsync(admin, id)).GetProperty("answers").GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task What_is_stored_does_not_point_to_the_person()
    {
        var (company, _, id) = await PublishAsync();
        var person = await HireAsync(company);
        await OkAsync(AnswerAsync(person.Client, id, 2, $"Yılmaz bana {person.Email} adresinden ulaşsın"));

        var row = (await RowsAsync<PendingResponse>(company.Id)).Single();
        var stored = JsonSerializer.Serialize(row);
        stored.ShouldNotContain(person.UserId.ToString());
        stored.ShouldNotContain(person.MemberId.ToString());
        stored.ShouldNotContain(person.Email);
        row.GetAnswers().Single(a => a.Text is not null).Text.ShouldBe("[isim] bana [e-posta] adresinden ulaşsın");
        // Nor does the key beside it: it is encrypted.
        var secret = (await RowsAsync<SurveySecret>(company.Id)).Single();
        Convert.FromBase64String(secret.ProtectedKey).Length.ShouldBeGreaterThan(32);
        var pseudonym = await api.InsideAsync(s => s.GetRequiredService<ParticipationDesk>().GetPseudonymAsync(id, person.UserId), company.Id);
        row.Pseudonym.ShouldBe(pseudonym);
    }

    [Fact]
    public async Task An_account_has_another_pseudonym_in_each_survey()
    {
        var (company, admin, first) = await PublishAsync();
        var draft = await OkAsync(admin.PostAsJsonAsync("/api/app/surveys", new { title = "İkinci", useTemplate = true }));
        var second = draft.GetProperty("id").GetGuid();
        await api.InsideAsync(async s =>
        {
            await s.GetRequiredService<ParticipationDesk>().CreateSecretAsync(second);
            return true;
        }, company.Id);

        var pseudonyms = await api.InsideAsync(async s =>
        {
            var desk = s.GetRequiredService<ParticipationDesk>();
            return new[] { await desk.GetPseudonymAsync(first, company.AdminId), await desk.GetPseudonymAsync(second, company.AdminId) };
        }, company.Id);

        pseudonyms.Distinct().Count().ShouldBe(2);
    }

    [Fact]
    public async Task Answers_must_fit_the_questions()
    {
        var (_, admin, id) = await PublishAsync();
        var questions = (await OpenAsync(admin, id)).GetProperty("questions").EnumerateArray().ToList();
        var ids = questions.Select(q => q.GetProperty("id").GetGuid()).ToList();
        var option = questions[1].GetProperty("options")[0].GetProperty("id").GetGuid();
        var scale = new { questionId = ids[0], number = 3 };
        object[][] wrong =
        [
            [],
            [new { questionId = ids[2], text = "Zorunlu olan eksik" }],
            [new { questionId = ids[0], number = 6 }],
            [new { questionId = ids[0], text = "üç" }],
            [scale, scale],
            [scale, new { questionId = Guid.NewGuid(), number = 3 }],
            [scale, new { questionId = ids[1], optionIds = new[] { Guid.NewGuid() } }],
            [scale, new { questionId = ids[1], optionIds = new[] { option, option } }],
            [scale, new { questionId = ids[2], text = new string('a', 1001) }]
        ];

        foreach (var answers in wrong)
        {
            (await SendAsync(admin, id, answers)).StatusCode.ShouldBe(HttpStatusCode.BadRequest, JsonSerializer.Serialize(answers));
        }

        await OkAsync(SendAsync(admin, id, scale));
    }

    [Fact]
    public async Task Only_the_invited_answer()
    {
        var (company, admin, id) = await PublishAsync();
        var person = await HireAsync(company);
        await OkAsync(AnswerAsync(person.Client, id, 5));
        var questionId = (await OpenAsync(person.Client, id)).GetProperty("questions")[0].GetProperty("id").GetGuid();
        var answer = new { questionId, number = 1 };
        var everyone = (await admin.GetFromJsonAsync<JsonElement>($"/api/app/surveys/{id}/invitees")).GetProperty("everyoneId").GetGuid();
        await OkAsync(admin.DeleteAsync($"/api/app/surveys/{id}/invitees/{everyone}"));

        (await person.Client.GetAsync($"/api/app/my-surveys/{id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await SendAsync(person.Client, id, answer)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var stranger = await api.OpenCompanyAsync();
        (await SendAsync(await api.SignInAsync(stranger.AdminEmail, stranger.Id), id, answer)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await SendAsync(api.CreateClient(), id, answer)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        // What was answered before counts.
        (await RowsAsync<PendingResponse>(company.Id)).Count.ShouldBe(1);
    }

    [Fact]
    public async Task Closing_leaves_counts_and_loose_comments_only()
    {
        var (company, admin, id) = await PublishAsync();
        var department = (await OkAsync(admin.PostAsJsonAsync("/api/app/departments", new { name = "Satış" }))).GetProperty("id").GetGuid();
        for (var i = 0; i < 5; i++)
        {
            await OkAsync(AnswerAsync((await HireAsync(company, department)).Client, id, 4, $"Satış yorumu {i}", 0, 1));
        }

        Person last = null!;
        for (var i = 0; i < 5; i++)
        {
            last = await HireAsync(company);
            await OkAsync(AnswerAsync(last.Client, id, 1));
        }

        await OkAsync(admin.PostAsync($"/api/app/surveys/{id}/close", null));

        (await RowsAsync<PendingResponse>(company.Id)).ShouldBeEmpty();
        (await RowsAsync<SurveySecret>(company.Id)).ShouldBeEmpty();
        var groups = await RowsAsync<SurveyResultGroup>(company.Id);
        groups.Select(g => (g.Department, g.ResponseCount)).ShouldBe([("Satış", 5), (null, 5)], ignoreOrder: true);
        var sales = groups.Single(g => g.Department == "Satış").Id;
        var tallies = (await RowsAsync<SurveyTally>(company.Id)).Where(t => t.GroupId == sales).ToList();
        tallies.Where(t => t.Number is not null).Select(t => (t.Number, t.Count)).ShouldBe([(4, 5)]);
        tallies.Count(t => t.OptionId is not null).ShouldBe(2);
        tallies.Where(t => t.OptionId is null && t.Number is null).Select(t => t.Count).ShouldBe([5, 5, 5]);
        (await RowsAsync<SurveyComment>(company.Id)).Count.ShouldBe(5);
        (await admin.GetFromJsonAsync<JsonElement>($"/api/app/surveys/{id}/invitees")).GetProperty("responseCount").GetInt32().ShouldBe(10);
        (await last.Client.GetAsync($"/api/app/my-surveys/{id}")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await SendAsync(last.Client, id, new { questionId = Guid.NewGuid(), number = 1 })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task A_survey_nobody_answered_closes_too()
    {
        var (company, admin, id) = await PublishAsync();

        await OkAsync(admin.PostAsync($"/api/app/surveys/{id}/close", null));

        (await RowsAsync<SurveyResultGroup>(company.Id)).ShouldBeEmpty();
    }
}

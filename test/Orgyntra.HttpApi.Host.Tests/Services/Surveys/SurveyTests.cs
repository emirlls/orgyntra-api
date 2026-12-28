using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Orgyntra.BackgroundWork;
using Orgyntra.Constants;
using Orgyntra.Entities.SurveyInvitations;
using Orgyntra.Entities.Surveys;
using Orgyntra.Enums.Companies;
using Orgyntra.Infrastructure;
using Orgyntra.Repositories.Surveys;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Orgyntra.Services.Surveys;

public class SurveyTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private sealed record Person(string Email, Guid MemberId, HttpClient Client);

    private static readonly object[] TwoQuestions =
    [
        new { kind = "Scale", topic = "Workload", text = "İş yüküm uygun.", isRequired = true, options = Array.Empty<string>() },
        new { kind = "SingleChoice", topic = "Tools", text = "En çok hangisi eksik?", isRequired = false, options = new[] { "Donanım", "Yazılım" } }
    ];

    private async Task<(TestCompany Company, HttpClient Admin)> OpenAsync()
    {
        var company = await api.OpenCompanyAsync();
        return (company, await api.SignInAsync(company.AdminEmail, company.Id));
    }

    /// <summary>Someone with an own company who also works in this one.</summary>
    private async Task<Person> HireAsync(TestCompany company, CompanyRole role = CompanyRole.Employee)
    {
        var person = await api.OpenCompanyAsync();
        var member = await api.AddMemberAsync(company.Id, person.AdminId, role);
        return new Person(person.AdminEmail, member.Id, await api.SignInAsync(person.AdminEmail, company.Id));
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.ShouldBe(HttpStatusCode.OK, body);
        return JsonDocument.Parse(body).RootElement;
    }

    private static async Task OkAsync(Task<HttpResponseMessage> request)
    {
        var response = await request;
        response.IsSuccessStatusCode.ShouldBeTrue(await response.Content.ReadAsStringAsync());
    }

    private static Task<HttpResponseMessage> SaveAsync(HttpClient client, JsonElement survey, object[] questions, DateTime? endsAt, string title = "Nabız")
        => client.PutAsJsonAsync($"/api/app/surveys/{survey.GetProperty("id").GetGuid()}", new
        {
            title, description = "Açıklama", endsAt, questions, concurrencyStamp = survey.GetProperty("concurrencyStamp").GetString()
        });

    private static async Task<Guid> DraftAsync(HttpClient client)
    {
        var survey = await ReadAsync(await client.PostAsJsonAsync("/api/app/surveys", new { title = "Nabız" }));
        await OkAsync(SaveAsync(client, survey, TwoQuestions, DateTime.UtcNow.AddDays(7)));
        return survey.GetProperty("id").GetGuid();
    }

    private static Task<HttpResponseMessage> InviteAsync(HttpClient client, Guid id, bool everyone = false, Guid[]? teamIds = null, Guid[]? memberIds = null)
        => client.PostAsJsonAsync($"/api/app/surveys/{id}/invitees", new { everyone, teamIds = teamIds ?? [], memberIds = memberIds ?? [] });

    private static Task<HttpResponseMessage> PublishAsync(HttpClient client, Guid id) => client.PostAsync($"/api/app/surveys/{id}/publish", null);

    private static async Task<JsonElement> InviteesAsync(HttpClient client, Guid id)
        => await client.GetFromJsonAsync<JsonElement>($"/api/app/surveys/{id}/invitees");

    private static async Task<List<Guid>> MineAsync(HttpClient client)
        => (await client.GetFromJsonAsync<JsonElement>("/api/app/my-surveys")).GetProperty("items").EnumerateArray()
            .Select(s => s.GetProperty("id").GetGuid()).ToList();

    private static async Task<Guid> TeamAsync(HttpClient admin, params Guid[] memberIds)
    {
        var id = (await ReadAsync(await admin.PostAsJsonAsync("/api/app/teams", new { name = $"Takım {Guid.NewGuid():N}" }))).GetProperty("id").GetGuid();
        if (memberIds.Length > 0)
        {
            await OkAsync(admin.PostAsJsonAsync($"/api/app/teams/{id}/members", new { memberIds }));
        }

        return id;
    }

    [Fact]
    public async Task The_template_comes_in_the_language_of_the_request()
    {
        var (_, admin) = await OpenAsync();
        foreach (var (language, word) in new[] { ("tr", "Yönetim"), ("en", "Management") })
        {
            admin.DefaultRequestHeaders.Remove("Accept-Language");
            admin.DefaultRequestHeaders.Add("Accept-Language", language);
            var survey = await ReadAsync(await admin.PostAsJsonAsync("/api/app/surveys", new { title = "Şablon", useTemplate = true }));
            var questions = survey.GetProperty("questions").EnumerateArray().ToList();
            questions.Count.ShouldBe(13);
            questions[1].GetProperty("text").GetString()!.ShouldStartWith(word);
        }
    }

    [Fact]
    public async Task A_draft_is_saved_as_a_whole_and_in_order()
    {
        var (_, admin) = await OpenAsync();
        var id = await DraftAsync(admin);
        var first = await admin.GetFromJsonAsync<JsonElement>($"/api/app/surveys/{id}");
        first.GetProperty("questions").EnumerateArray().Select(q => q.GetProperty("kind").GetString()).ShouldBe(["Scale", "SingleChoice"]);
        first.GetProperty("endsAt").GetString()!.ShouldEndWith("Z");

        await OkAsync(SaveAsync(admin, first, TwoQuestions.Reverse().ToArray(), null, "Yeni ad"));

        var second = await admin.GetFromJsonAsync<JsonElement>($"/api/app/surveys/{id}");
        second.GetProperty("title").GetString().ShouldBe("Yeni ad");
        second.GetProperty("questions").EnumerateArray().Select(q => q.GetProperty("kind").GetString()).ShouldBe(["SingleChoice", "Scale"]);
        second.GetProperty("questions")[0].GetProperty("options").EnumerateArray().Select(o => o.GetProperty("text").GetString()).ShouldBe(["Donanım", "Yazılım"]);
        // The first copy is old now; saving it would undo what was just saved.
        (await SaveAsync(admin, first, TwoQuestions, null)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Options_must_fit_the_kind_of_question()
    {
        var (_, admin) = await OpenAsync();
        var survey = await ReadAsync(await admin.PostAsJsonAsync("/api/app/surveys", new { title = "Seçenekler" }));

        foreach (var (kind, options) in new[]
                 {
                     ("SingleChoice", new[] { "Tek" }), ("MultipleChoice", new[] { "Aynı", " aynı" }), ("Scale", new[] { "Bir", "İki" })
                 })
        {
            object[] questions = [new { kind, text = "Soru", isRequired = true, options }];
            (await SaveAsync(admin, survey, questions, null)).StatusCode.ShouldBe(HttpStatusCode.BadRequest, kind);
        }
    }

    [Fact]
    public async Task Publishing_needs_questions_an_end_and_someone_to_ask()
    {
        var (_, admin) = await OpenAsync();
        var survey = await ReadAsync(await admin.PostAsJsonAsync("/api/app/surveys", new { title = "Eksik" }));
        var id = survey.GetProperty("id").GetGuid();
        await OkAsync(InviteAsync(admin, id, everyone: true));

        async Task RefusedAsync(string code)
        {
            var response = await PublishAsync(admin, id);
            response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            (await response.Content.ReadAsStringAsync()).ShouldContain(code);
        }

        await RefusedAsync(ErrorCodes.SurveyWithoutQuestions);
        survey = await ReadAsync(await SaveAsync(admin, survey, TwoQuestions, DateTime.UtcNow.AddMinutes(-1)));
        await RefusedAsync(ErrorCodes.SurveyEndNotInFuture);
        await ReadAsync(await SaveAsync(admin, survey, TwoQuestions, DateTime.UtcNow.AddDays(1)));
        await OkAsync(admin.DeleteAsync($"/api/app/surveys/{id}/invitees/{(await InviteesAsync(admin, id)).GetProperty("everyoneId").GetGuid()}"));
        await RefusedAsync(ErrorCodes.SurveyWithoutInvitees);
    }

    [Fact]
    public async Task A_published_survey_keeps_its_questions()
    {
        var (_, admin) = await OpenAsync();
        var id = await DraftAsync(admin);
        await OkAsync(InviteAsync(admin, id, everyone: true));
        await OkAsync(PublishAsync(admin, id));
        var survey = await admin.GetFromJsonAsync<JsonElement>($"/api/app/surveys/{id}");

        (await SaveAsync(admin, survey, [], DateTime.UtcNow.AddDays(1))).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await admin.DeleteAsync($"/api/app/surveys/{id}")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await PublishAsync(admin, id)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        await OkAsync(admin.PutAsJsonAsync($"/api/app/surveys/{id}/end", new { endsAt = DateTime.UtcNow.AddDays(30) }));
        (await admin.PutAsJsonAsync($"/api/app/surveys/{id}/end", new { endsAt = DateTime.UtcNow.AddDays(-1) })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Only_the_invited_see_a_survey_and_only_while_it_is_open()
    {
        var (company, admin) = await OpenAsync();
        var invited = await HireAsync(company);
        var other = await HireAsync(company);
        var id = await DraftAsync(admin);
        await OkAsync(InviteAsync(admin, id, memberIds: [invited.MemberId]));
        (await MineAsync(invited.Client)).ShouldBeEmpty();

        await OkAsync(PublishAsync(admin, id));
        (await MineAsync(invited.Client)).ShouldBe([id]);
        (await MineAsync(other.Client)).ShouldBeEmpty();

        await OkAsync(admin.PostAsync($"/api/app/surveys/{id}/close", null));
        (await MineAsync(invited.Client)).ShouldBeEmpty();
        // It ended now, not in a week as planned.
        (await admin.GetFromJsonAsync<JsonElement>($"/api/app/surveys/{id}")).GetProperty("endsAt").GetDateTime().ShouldBeLessThanOrEqualTo(DateTime.UtcNow);
        (await InviteAsync(admin, id, everyone: true)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await admin.PostAsync($"/api/app/surveys/{id}/close", null)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task An_invited_team_counts_as_it_is_now()
    {
        var (company, admin) = await OpenAsync();
        var first = await HireAsync(company);
        var late = await HireAsync(company);
        var team = await TeamAsync(admin, first.MemberId);
        var id = await DraftAsync(admin);
        await OkAsync(InviteAsync(admin, id, teamIds: [team]));
        await OkAsync(PublishAsync(admin, id));

        await OkAsync(admin.PostAsJsonAsync($"/api/app/teams/{team}/members", new { memberIds = new[] { late.MemberId } }));
        (await MineAsync(late.Client)).ShouldBe([id]);

        await OkAsync(admin.DeleteAsync($"/api/app/teams/{team}/members/{first.MemberId}"));
        (await MineAsync(first.Client)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Someone_who_joins_later_can_be_invited_and_is_counted_once()
    {
        var (company, admin) = await OpenAsync();
        var id = await DraftAsync(admin);
        await OkAsync(InviteAsync(admin, id, everyone: true));
        await OkAsync(PublishAsync(admin, id));

        var late = await HireAsync(company);
        var team = await TeamAsync(admin, late.MemberId);
        await OkAsync(InviteAsync(admin, id, everyone: true, teamIds: [team], memberIds: [late.MemberId]));
        await OkAsync(InviteAsync(admin, id, everyone: true, teamIds: [team], memberIds: [late.MemberId]));

        (await MineAsync(late.Client)).ShouldBe([id]);
        var invitees = await InviteesAsync(admin, id);
        invitees.GetProperty("invitedCount").GetInt32().ShouldBe(2);
        invitees.GetProperty("teams").GetArrayLength().ShouldBe(1);
        invitees.GetProperty("members").EnumerateArray().Single().GetProperty("email").GetString().ShouldBe(late.Email);
    }

    [Fact]
    public async Task The_link_lets_members_in_and_nobody_else()
    {
        var (company, admin) = await OpenAsync();
        var member = await HireAsync(company);
        var stranger = await api.OpenCompanyAsync();
        var id = await DraftAsync(admin);
        await OkAsync(admin.PostAsync($"/api/app/surveys/{id}/link", null));
        var code = (await InviteesAsync(admin, id)).GetProperty("inviteCode").GetString();
        // Works from whatever company the member is in.
        var elsewhere = await api.SignInAsync(member.Email);
        Task<HttpResponseMessage> JoinAsync(HttpClient client, string? with) => client.PostAsJsonAsync("/api/app/my-surveys/join", new { code = with });

        (await JoinAsync(elsewhere, code)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        await OkAsync(PublishAsync(admin, id));
        (await JoinAsync(api.CreateClient(), code)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await JoinAsync(await api.SignInAsync(stranger.AdminEmail), code)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        (await ReadAsync(await JoinAsync(elsewhere, code))).GetProperty("companyId").GetGuid().ShouldBe(company.Id);
        await OkAsync(JoinAsync(elsewhere, code));
        (await MineAsync(member.Client)).ShouldBe([id]);

        // Managers see that one came, not who.
        var invitees = await InviteesAsync(admin, id);
        invitees.GetProperty("linkCount").GetInt32().ShouldBe(1);
        invitees.GetProperty("members").GetArrayLength().ShouldBe(0);
        invitees.GetRawText().ShouldNotContain(member.MemberId.ToString());

        await OkAsync(admin.PostAsync($"/api/app/surveys/{id}/link", null));
        (await JoinAsync((await HireAsync(company)).Client, code)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Choosing_someone_who_came_by_the_link_keeps_one_invitation()
    {
        var (company, admin) = await OpenAsync();
        var member = await HireAsync(company);
        var id = await DraftAsync(admin);
        await OkAsync(admin.PostAsync($"/api/app/surveys/{id}/link", null));
        await OkAsync(PublishAsync(admin, id));
        var code = (await InviteesAsync(admin, id)).GetProperty("inviteCode").GetString();
        await OkAsync(member.Client.PostAsJsonAsync("/api/app/my-surveys/join", new { code }));

        await OkAsync(InviteAsync(admin, id, memberIds: [member.MemberId]));

        var invitees = await InviteesAsync(admin, id);
        invitees.GetProperty("linkCount").GetInt32().ShouldBe(0);
        invitees.GetProperty("members").GetArrayLength().ShouldBe(1);
    }

    [Fact]
    public async Task A_survey_past_its_end_is_closed_and_forgets_who_used_the_link()
    {
        var (company, admin) = await OpenAsync();
        var member = await HireAsync(company);
        var id = await DraftAsync(admin);
        await OkAsync(admin.PostAsync($"/api/app/surveys/{id}/link", null));
        await OkAsync(PublishAsync(admin, id));
        var code = (await InviteesAsync(admin, id)).GetProperty("inviteCode").GetString();
        await OkAsync(member.Client.PostAsJsonAsync("/api/app/my-surveys/join", new { code }));
        await api.InsideAsync(async services =>
        {
            var surveys = services.GetRequiredService<ISurveyRepository>();
            var survey = await surveys.GetAsync(id);
            typeof(Survey).GetProperty(nameof(Survey.EndsAt))!.SetValue(survey, DateTime.UtcNow.AddMinutes(-1));
            return await surveys.UpdateAsync(survey);
        }, company.Id);
        // Over, though nothing has closed it yet.
        (await MineAsync(member.Client)).ShouldBeEmpty();

        using (var scope = api.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<SurveyCloser>().CloseDueAsync(scope.ServiceProvider);
        }

        (await admin.GetFromJsonAsync<JsonElement>($"/api/app/surveys/{id}")).GetProperty("status").GetString().ShouldBe("Closed");
        (await InviteesAsync(admin, id)).GetProperty("invitedCount").GetInt32().ShouldBe(1);
        (await api.InsideAsync(s => s.GetRequiredService<IRepository<SurveyInvitation, Guid>>().CountAsync(x => x.SurveyId == id), company.Id)).ShouldBe(0);
    }

    [Fact]
    public async Task Another_companys_survey_and_people_cannot_be_reached()
    {
        var (company, admin) = await OpenAsync();
        var (_, stranger) = await OpenAsync();
        var member = await HireAsync(company);
        var team = await TeamAsync(admin, member.MemberId);
        var id = await DraftAsync(admin);
        var own = await DraftAsync(stranger);

        (await stranger.GetAsync($"/api/app/surveys/{id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await stranger.GetAsync($"/api/app/surveys/{id}/invitees")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await PublishAsync(stranger, id)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await stranger.DeleteAsync($"/api/app/surveys/{id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await InviteAsync(stranger, own, teamIds: [team])).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await InviteAsync(stranger, own, memberIds: [member.MemberId])).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData(CompanyRole.PeopleOps, HttpStatusCode.OK)]
    [InlineData(CompanyRole.ReportViewer, HttpStatusCode.Forbidden)]
    [InlineData(CompanyRole.Employee, HttpStatusCode.Forbidden)]
    public async Task Only_survey_managers_reach_them(CompanyRole role, HttpStatusCode expected)
    {
        var (company, admin) = await OpenAsync();
        var person = await HireAsync(company, role);
        var id = await DraftAsync(admin);

        (await person.Client.GetAsync("/api/app/surveys")).StatusCode.ShouldBe(expected);
        (await person.Client.GetAsync($"/api/app/surveys/{id}")).StatusCode.ShouldBe(expected);
        (await person.Client.GetAsync($"/api/app/surveys/{id}/invitees")).StatusCode.ShouldBe(expected);
        (await person.Client.PostAsJsonAsync("/api/app/surveys", new { title = "Deneme" })).StatusCode.ShouldBe(expected);
        (await person.Client.GetAsync("/api/app/my-surveys")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}

using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Orgyntra.BackgroundWork;
using Orgyntra.Entities.AuditEntries;
using Orgyntra.Entities.Surveys;
using Orgyntra.EntityFrameworkCore;
using Orgyntra.Enums.Audit;
using Orgyntra.Enums.Companies;
using Orgyntra.Enums.Surveys;
using Orgyntra.Infrastructure;
using Orgyntra.Repositories.AuditEntries;
using Orgyntra.Repositories.Surveys;
using Shouldly;
using Volo.Abp.EntityFrameworkCore;
using Xunit;

namespace Orgyntra.Services.Audit;

public class AuditLogTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private static async Task<JsonElement> OkAsync(Task<HttpResponseMessage> request)
    {
        var response = await request;
        var body = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue(body);
        return body.Length == 0 ? default : JsonDocument.Parse(body).RootElement;
    }

    private static async Task<JsonElement[]> LogAsync(HttpClient admin)
        => (await OkAsync(admin.GetAsync("/api/app/audit-log?maxResultCount=100"))).GetProperty("items").EnumerateArray().ToArray();

    private static string[] Actions(JsonElement[] log) => log.Select(e => e.GetProperty("action").GetString()!).ToArray();

    /// <summary>A person with an own company, so that they have an account, who is also a member of this one.</summary>
    private async Task<(HttpClient Client, Guid MemberId)> HireAsync(TestCompany company, CompanyRole role)
    {
        var person = await api.OpenCompanyAsync();
        var member = await api.AddMemberAsync(company.Id, person.AdminId, role);
        return (await api.SignInAsync(person.AdminEmail, company.Id), member.Id);
    }

    private Task<Guid> AddSurveyAsync(Guid companyId) => api.InsideAsync(async services =>
    {
        var survey = new Survey(Guid.NewGuid(), companyId, "Nabız", DateTime.UtcNow);
        survey.Describe("Nabız", null, DateTime.UtcNow.AddDays(1));
        survey.SetQuestions([new NewQuestion(QuestionKind.Text, null, "Soru", false, [])], Guid.NewGuid);
        survey.RenewInviteCode();
        await services.GetRequiredService<ISurveyRepository>().InsertAsync(survey);
        return survey.Id;
    }, companyId);

    [Fact]
    public async Task Work_on_people_is_logged_with_who_did_it_and_without_addresses()
    {
        var company = await api.OpenCompanyAsync();
        var admin = await api.SignInAsync(company.AdminEmail, company.Id);
        var (_, memberId) = await HireAsync(company, CompanyRole.Employee);
        var team = (await OkAsync(admin.PostAsJsonAsync("/api/app/teams", new { name = "Mobil" }))).GetProperty("id").GetGuid();
        await OkAsync(admin.PostAsJsonAsync($"/api/app/teams/{team}/members", new { memberIds = new[] { memberId } }));
        await OkAsync(admin.PostAsJsonAsync("/api/app/invitations", new { email = "gizlikisi@ornek.test", role = "ReportViewer" }));
        await OkAsync(admin.PutAsJsonAsync($"/api/app/members/{memberId}", new { role = "PeopleOps", departmentId = (Guid?)null }));
        await OkAsync(admin.DeleteAsync($"/api/app/members/{memberId}"));

        var log = await LogAsync(admin);
        Actions(log).ShouldBe(["MemberRemoved", "MemberRoleChanged", "MemberInvited", "TeamMembersAdded", "TeamCreated", "CompanyOpened"]);
        log.ShouldAllBe(e => e.GetProperty("actor").GetString() == "Person" && e.GetProperty("actorName").GetString() == "Ayşe Yılmaz");
        log[1].GetProperty("role").GetString().ShouldBe("PeopleOps");
        log[1].GetProperty("person").GetString().ShouldBe("Ayşe Yılmaz");
        log[2].GetProperty("subject").GetString().ShouldBe("g***@ornek.test");
        log[4].GetProperty("subject").GetString().ShouldBe("Mobil");
    }

    [Fact]
    public async Task What_changes_nothing_is_not_logged()
    {
        var company = await api.OpenCompanyAsync();
        var admin = await api.SignInAsync(company.AdminEmail, company.Id);
        var (_, memberId) = await HireAsync(company, CompanyRole.Employee);
        await OkAsync(admin.PutAsJsonAsync($"/api/app/members/{memberId}", new { role = "Employee", departmentId = (Guid?)null }));
        (await admin.PutAsJsonAsync("/api/app/company", new { name = "x" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        Actions(await LogAsync(admin)).ShouldBe(["CompanyOpened"]);
    }

    /// <summary>The times of joining and answering would tell the administrator who took part.</summary>
    [Fact]
    public async Task Taking_part_in_a_survey_leaves_no_trace()
    {
        var company = await api.OpenCompanyAsync();
        var admin = await api.SignInAsync(company.AdminEmail, company.Id);
        var (employee, _) = await HireAsync(company, CompanyRole.Employee);
        var id = await AddSurveyAsync(company.Id);
        await OkAsync(admin.PostAsync($"/api/app/surveys/{id}/publish", null));
        var before = Actions(await LogAsync(admin));

        var code = (await OkAsync(admin.GetAsync($"/api/app/surveys/{id}/invitees"))).GetProperty("inviteCode").GetString();
        await OkAsync(employee.PostAsJsonAsync("/api/app/my-surveys/join", new { code }));
        var question = (await OkAsync(employee.GetAsync($"/api/app/my-surveys/{id}"))).GetProperty("questions")[0].GetProperty("id").GetGuid();
        await OkAsync(employee.PutAsJsonAsync($"/api/app/my-surveys/{id}/answers", new { answers = new[] { new { questionId = question, text = "Yanıt" } } }));

        before.ShouldBe(["SurveyPublished", "CompanyOpened"]);
        Actions(await LogAsync(admin)).ShouldBe(before);
    }

    [Fact]
    public async Task A_survey_closed_by_its_time_was_closed_by_nobody()
    {
        var company = await api.OpenCompanyAsync();
        var admin = await api.SignInAsync(company.AdminEmail, company.Id);
        var id = await AddSurveyAsync(company.Id);
        await OkAsync(admin.PostAsync($"/api/app/surveys/{id}/publish", null));
        await api.InsideAsync(async services =>
        {
            var database = await services.GetRequiredService<IDbContextProvider<OrgyntraDbContext>>().GetDbContextAsync();
            return await database.Surveys.Where(s => s.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.EndsAt, DateTime.UtcNow.AddMinutes(-1)));
        }, company.Id);

        using var scope = api.Services.CreateScope();
        await ActivatorUtilities.CreateInstance<SurveyCloser>(scope.ServiceProvider).CloseDueAsync(scope.ServiceProvider);

        var closed = (await LogAsync(admin))[0];
        closed.GetProperty("action").GetString().ShouldBe("SurveyClosed");
        closed.GetProperty("actor").GetString().ShouldBe("Automatic");
        closed.GetProperty("actorName").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Only_the_company_admin_reads_it_and_only_of_the_own_company()
    {
        var company = await api.OpenCompanyAsync();
        foreach (var role in new[] { CompanyRole.PeopleOps, CompanyRole.ReportViewer, CompanyRole.Employee })
        {
            var (client, _) = await HireAsync(company, role);
            (await client.GetAsync("/api/app/audit-log")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        var other = await api.OpenCompanyAsync();
        var log = await LogAsync(await api.SignInAsync(other.AdminEmail, other.Id));
        log.Single().GetProperty("subject").GetString().ShouldBe(other.Name);
        (await (await api.SignInAsync(other.AdminEmail, company.Id)).GetAsync("/api/app/audit-log")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await (await api.SignInAsync(ApiFactory.AdminEmail)).GetAsync("/api/app/audit-log")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await (await api.SignInAsync(other.AdminEmail)).GetAsync("/api/app/platform/audit-log")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Entries_older_than_a_year_are_deleted()
    {
        var company = await api.OpenCompanyAsync();
        await api.InsideAsync(services => services.GetRequiredService<IAuditEntryRepository>().InsertAsync(new AuditEntry(
            Guid.NewGuid(), company.Id, DateTime.UtcNow.AddDays(-366), AuditAction.TeamCreated, null, "Eski", null, null)), company.Id);
        using var scope = api.Services.CreateScope();
        await OldAuditEntryCleaner.CleanAsync(scope.ServiceProvider);

        Actions(await LogAsync(await api.SignInAsync(company.AdminEmail, company.Id))).ShouldBe(["CompanyOpened"]);
    }
}

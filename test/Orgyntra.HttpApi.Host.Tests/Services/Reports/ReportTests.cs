using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Orgyntra.Enums.Companies;
using Orgyntra.Infrastructure;
using Shouldly;
using Xunit;

namespace Orgyntra.Services.Reports;

public class ReportTests(ApiFactory api) : IClassFixture<ApiFactory>
{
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

    /// <summary>A published survey that the administrator has answered.</summary>
    private async Task<(TestCompany Company, HttpClient Admin, Guid Id)> AnswerAsync()
    {
        var company = await api.OpenCompanyAsync();
        var admin = await api.SignInAsync(company.AdminEmail, company.Id);
        var survey = await OkAsync(admin.PostAsJsonAsync("/api/app/surveys", new { title = "Nabız" }));
        var id = survey.GetProperty("id").GetGuid();
        object[] questions =
        [
            new { kind = "Scale", topic = "Workload", text = "İş yüküm uygun.", isRequired = true, options = Array.Empty<string>() },
            new { kind = "SingleChoice", text = "Nerede?", isRequired = false, options = new[] { "Ofis", "Ev" } },
            new { kind = "Text", text = "Ne değişsin?", isRequired = false, options = Array.Empty<string>() }
        ];
        await OkAsync(admin.PutAsJsonAsync($"/api/app/surveys/{id}", new
        {
            title = "Nabız", endsAt = DateTime.UtcNow.AddDays(3), questions, concurrencyStamp = survey.GetProperty("concurrencyStamp").GetString()
        }));
        await OkAsync(admin.PostAsJsonAsync($"/api/app/surveys/{id}/invitees", new { everyone = true }));
        await OkAsync(admin.PostAsync($"/api/app/surveys/{id}/publish", null));
        var asked = (await admin.GetFromJsonAsync<JsonElement>($"/api/app/my-surveys/{id}")).GetProperty("questions");
        await OkAsync(admin.PutAsJsonAsync($"/api/app/my-surveys/{id}/answers", new
        {
            answers = new object[]
            {
                new { questionId = asked[0].GetProperty("id").GetGuid(), number = 4 },
                new { questionId = asked[1].GetProperty("id").GetGuid(), optionIds = new[] { asked[1].GetProperty("options")[1].GetProperty("id").GetGuid() } },
                new { questionId = asked[2].GetProperty("id").GetGuid(), text = "Gizli kalacak cümle" }
            }
        }));
        return (company, admin, id);
    }

    [Fact]
    public async Task There_is_no_report_before_the_end_and_one_at_every_participation_after_it()
    {
        var (_, admin, id) = await AnswerAsync();
        (await admin.GetAsync($"/api/app/reports/{id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await admin.GetFromJsonAsync<JsonElement>("/api/app/reports")).GetProperty("totalCount").GetInt32().ShouldBe(0);

        await OkAsync(admin.PostAsync($"/api/app/surveys/{id}/close", null));

        var body = await admin.GetStringAsync($"/api/app/reports/{id}");
        body.ShouldNotContain("Gizli kalacak");
        var report = JsonDocument.Parse(body).RootElement;
        report.GetProperty("responseCount").GetInt32().ShouldBe(1);
        report.GetProperty("invitedCount").GetInt32().ShouldBe(1);
        report.GetProperty("isParticipationLow").GetBoolean().ShouldBeTrue();
        report.GetProperty("departments").ValueKind.ShouldBe(JsonValueKind.Null);
        report.GetProperty("topics")[0].GetProperty("average").GetDecimal().ShouldBe(4m);
        var questions = report.GetProperty("questions");
        questions[1].GetProperty("answers").EnumerateArray().Select(a => (a.GetProperty("option").GetString(), a.GetProperty("count").GetInt32()))
            .ShouldBe([("Ofis", 0), ("Ev", 1)]);
        questions[2].GetProperty("answerCount").GetInt32().ShouldBe(1);
        questions[2].GetProperty("answers").GetArrayLength().ShouldBe(0);
        var listed = (await admin.GetFromJsonAsync<JsonElement>("/api/app/reports")).GetProperty("items")[0];
        listed.GetProperty("id").GetGuid().ShouldBe(id);
        listed.GetProperty("responseCount").GetInt32().ShouldBe(1);
    }

    [Fact]
    public async Task Reports_are_for_those_who_may_see_them_in_the_same_company()
    {
        var (company, admin, id) = await AnswerAsync();
        await OkAsync(admin.PostAsync($"/api/app/surveys/{id}/close", null));

        foreach (var (role, status) in new[]
                 {
                     (CompanyRole.PeopleOps, HttpStatusCode.OK), (CompanyRole.ReportViewer, HttpStatusCode.OK), (CompanyRole.Employee, HttpStatusCode.Forbidden)
                 })
        {
            var client = await HireAsync(company, role);
            (await client.GetAsync("/api/app/reports")).StatusCode.ShouldBe(status, role.ToString());
            (await client.GetAsync($"/api/app/reports/{id}")).StatusCode.ShouldBe(status, role.ToString());
        }

        var stranger = await api.OpenCompanyAsync();
        var other = await api.SignInAsync(stranger.AdminEmail, stranger.Id);
        (await other.GetAsync($"/api/app/reports/{id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await other.GetFromJsonAsync<JsonElement>("/api/app/reports")).GetProperty("totalCount").GetInt32().ShouldBe(0);
        (await api.CreateClient().GetAsync($"/api/app/reports/{id}")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}

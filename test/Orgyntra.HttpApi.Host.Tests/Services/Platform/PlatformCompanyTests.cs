using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Orgyntra.Infrastructure;
using Shouldly;
using Xunit;

namespace Orgyntra.Services.Platform;

public class PlatformCompanyTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private const string Companies = "/api/app/platform/companies";

    private static string Unique() => Guid.NewGuid().ToString("N")[..8];

    private static async Task<JsonElement> FindAsync(HttpClient platform, string name)
        => (await platform.GetFromJsonAsync<JsonElement>($"{Companies}?filter={Uri.EscapeDataString(name)}")).GetProperty("items").EnumerateArray().Single();

    private Task<HttpResponseMessage> AcceptAsync(string email) => api.CreateClient().PostAsJsonAsync("/api/app/invitation-acceptance/sign-up",
        new { token = api.Mailbox.TokenFor(email), name = "Can", surname = "Er", password = ApiFactory.Password });

    [Fact]
    public async Task An_opened_company_gets_its_admin_by_invitation()
    {
        var platform = await api.SignInAsync(ApiFactory.AdminEmail);
        var (name, wrong, email) = ($"Açılan {Unique()}", $"{Unique()}@yanlis.test", $"{Unique()}@dogru.test");
        (await platform.PostAsJsonAsync(Companies, new { name, email = wrong })).IsSuccessStatusCode.ShouldBeTrue();
        (await platform.PostAsJsonAsync(Companies, new { name, email })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var id = (await FindAsync(platform, name)).GetProperty("id").GetGuid();

        (await platform.PostAsJsonAsync($"{Companies}/{id}/admin-invitation", new { email })).IsSuccessStatusCode.ShouldBeTrue();
        (await AcceptAsync(wrong)).StatusCode.ShouldBe(HttpStatusCode.Gone);
        (await AcceptAsync(email)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var admin = await api.SignInAsync(email, id);
        (await admin.GetFromJsonAsync<JsonElement>("/api/app/company")).GetProperty("role").GetString().ShouldBe("CompanyAdmin");
        (await FindAsync(platform, name)).GetProperty("memberCount").GetInt32().ShouldBe(1);
        (await platform.PostAsJsonAsync($"{Companies}/{id}/admin-invitation", new { email = wrong })).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        var log = (await admin.GetFromJsonAsync<JsonElement>("/api/app/audit-log")).GetProperty("items").EnumerateArray().ToArray();
        log[0].GetProperty("actorName").GetString().ShouldBe("Can Er");
        log[1].GetProperty("actor").GetString().ShouldBe("Platform");
        log[1].GetProperty("actorName").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task A_suspended_company_is_shut_until_it_is_reopened()
    {
        var company = await api.OpenCompanyAsync();
        var admin = await api.SignInAsync(company.AdminEmail, company.Id);
        var invited = $"{Unique()}@orgyntra.test";
        (await admin.PostAsJsonAsync("/api/app/invitations", new { email = invited, role = "Employee" })).IsSuccessStatusCode.ShouldBeTrue();
        var platform = await api.SignInAsync(ApiFactory.AdminEmail);

        (await platform.PostAsync($"{Companies}/{company.Id}/suspend", null)).IsSuccessStatusCode.ShouldBeTrue();
        (await platform.PostAsync($"{Companies}/{company.Id}/suspend", null)).IsSuccessStatusCode.ShouldBeTrue();
        (await admin.GetAsync("/api/app/company")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await admin.GetAsync("/api/app/my-surveys")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await AcceptAsync(invited)).StatusCode.ShouldBe(HttpStatusCode.Gone);
        (await admin.GetFromJsonAsync<JsonElement>("/api/app/me")).GetProperty("companies")[0].GetProperty("isSuspended").GetBoolean().ShouldBeTrue();
        (await FindAsync(platform, company.Name)).GetProperty("suspendedAt").ValueKind.ShouldBe(JsonValueKind.String);

        (await platform.PostAsync($"{Companies}/{company.Id}/reopen", null)).IsSuccessStatusCode.ShouldBeTrue();
        (await admin.GetAsync("/api/app/company")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await AcceptAsync(invited)).StatusCode.ShouldBe(HttpStatusCode.OK);

        foreach (var (client, path) in new[] { (admin, "/api/app/audit-log"), (platform, "/api/app/platform/audit-log") })
        {
            var entries = (await client.GetFromJsonAsync<JsonElement>(path)).GetProperty("items").EnumerateArray()
                .Where(e => e.GetProperty("subject").GetString() == company.Name).Select(e => e.GetProperty("action").GetString());
            entries.Take(2).ShouldBe(["CompanyReopened", "CompanySuspended"]);
        }
    }

    [Fact]
    public async Task Usage_adds_the_companies_up()
    {
        var platform = await api.SignInAsync(ApiFactory.AdminEmail);
        var before = await platform.GetFromJsonAsync<JsonElement>($"{Companies}/usage");
        await api.OpenCompanyAsync();
        var after = await platform.GetFromJsonAsync<JsonElement>($"{Companies}/usage");

        (after.GetProperty("companyCount").GetInt32() - before.GetProperty("companyCount").GetInt32()).ShouldBe(1);
        (after.GetProperty("memberCount").GetInt32() - before.GetProperty("memberCount").GetInt32()).ShouldBe(1);
    }

    [Fact]
    public async Task A_company_admin_cannot_manage_companies()
    {
        var company = await api.OpenCompanyAsync();
        foreach (var client in new[] { await api.SignInAsync(company.AdminEmail), await api.SignInAsync(company.AdminEmail, company.Id) })
        {
            (await client.PostAsync($"{Companies}/{company.Id}/suspend", null)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await client.PostAsJsonAsync(Companies, new { name = "Yeni", email = "a@b.test" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await client.GetAsync($"{Companies}/usage")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
    }
}

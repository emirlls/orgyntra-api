using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Orgyntra.Common;
using Orgyntra.Entities.CompanyInvitations;
using Orgyntra.Entities.Departments;
using Orgyntra.Infrastructure;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Orgyntra.Services.Companies;

public class PeopleTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private const string Acceptance = "/api/app/invitation-acceptance";

    private static string NewEmail() => $"kisi-{Guid.NewGuid():N}@orgyntra.test";

    private async Task<(TestCompany Company, HttpClient Admin)> OpenAsync()
    {
        var company = await api.OpenCompanyAsync();
        return (company, await api.SignInAsync(company.AdminEmail, company.Id));
    }

    private static async Task<Guid> CreateUnitAsync(HttpClient admin, string path, string name)
        => (await ReadAsync(await admin.PostAsJsonAsync($"/api/app/{path}", new { name }))).GetProperty("id").GetGuid();

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.ShouldBe(HttpStatusCode.OK, body);
        return JsonDocument.Parse(body).RootElement;
    }

    private async Task<string> InviteAsync(
        HttpClient admin, string email, string role = "Employee", Guid? departmentId = null, Guid? teamId = null)
    {
        var response = await admin.PostAsJsonAsync("/api/app/invitations", new { email, role, departmentId, teamId });
        response.IsSuccessStatusCode.ShouldBeTrue();
        // The administrator must not be able to open the invitation in the person's place.
        (await response.Content.ReadAsStringAsync()).ShouldBeEmpty();
        return api.Mailbox.TokenFor(email);
    }

    private Task<HttpResponseMessage> SignUpAsync(string token, string password = ApiFactory.Password)
        => api.CreateClient().PostAsJsonAsync($"{Acceptance}/sign-up", new { token, name = "Mehmet", surname = "Demir", password });

    private static async Task<JsonElement[]> ItemsAsync(HttpClient client, string path)
        => (await client.GetFromJsonAsync<JsonElement>($"/api/app/{path}")).GetProperty("items").EnumerateArray().ToArray();

    private static async Task<JsonElement> MemberAsync(HttpClient admin, string email)
        => (await ItemsAsync(admin, $"members?filter={email}")).Single();

    private async Task<Guid> JoinAsync(HttpClient admin, string email, string role = "Employee")
    {
        (await SignUpAsync(await InviteAsync(admin, email, role))).StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await MemberAsync(admin, email)).GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task An_invited_person_opens_an_account_and_lands_in_the_department_and_team()
    {
        var (company, admin) = await OpenAsync();
        var department = await CreateUnitAsync(admin, "departments", "Yazılım");
        var team = await CreateUnitAsync(admin, "teams", "Ödeme takımı");
        var email = NewEmail();
        var token = await InviteAsync(admin, email, departmentId: department, teamId: team);

        var preview = await ReadAsync(await api.CreateClient().PostAsJsonAsync($"{Acceptance}/preview", new { token }));
        preview.GetProperty("companyName").GetString().ShouldBe(company.Name);
        preview.GetProperty("email").GetString().ShouldBe(email);
        preview.GetProperty("hasAccount").GetBoolean().ShouldBeFalse();
        (await SignUpAsync(token)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var member = await MemberAsync(admin, email);
        member.GetProperty("role").GetString().ShouldBe("Employee");
        member.GetProperty("departmentId").GetGuid().ShouldBe(department);
        member.GetProperty("teamIds").EnumerateArray().Single().GetGuid().ShouldBe(team);
        (await ItemsAsync(admin, "teams")).Single().GetProperty("memberCount").GetInt32().ShouldBe(1);
        (await ItemsAsync(admin, "departments")).Single().GetProperty("memberCount").GetInt32().ShouldBe(1);
        (await ItemsAsync(admin, "invitations")).ShouldBeEmpty();
        (await (await api.SignInAsync(email, company.Id)).GetAsync("/api/app/company")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task A_link_works_once()
    {
        var (_, admin) = await OpenAsync();
        var token = await InviteAsync(admin, NewEmail());

        (await SignUpAsync(token)).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await SignUpAsync(token)).StatusCode.ShouldBe(HttpStatusCode.Gone);
    }

    [Fact]
    public async Task A_refused_password_does_not_use_the_link_up()
    {
        var (_, admin) = await OpenAsync();
        var token = await InviteAsync(admin, NewEmail());

        (await SignUpAsync(token, "kisa1")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        (await SignUpAsync(token)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Sending_again_and_cancelling_stop_the_old_link()
    {
        var (_, admin) = await OpenAsync();
        var email = NewEmail();
        var first = await InviteAsync(admin, email);
        var id = (await ItemsAsync(admin, "invitations")).Single().GetProperty("id").GetGuid();

        (await admin.PostAsync($"/api/app/invitations/{id}/resend", null)).IsSuccessStatusCode.ShouldBeTrue();
        var second = api.Mailbox.TokenFor(email);
        (await SignUpAsync(first)).StatusCode.ShouldBe(HttpStatusCode.Gone);

        (await admin.DeleteAsync($"/api/app/invitations/{id}")).IsSuccessStatusCode.ShouldBeTrue();
        (await SignUpAsync(second)).StatusCode.ShouldBe(HttpStatusCode.Gone);
    }

    [Fact]
    public async Task A_mail_that_cannot_be_sent_is_reported()
    {
        var (_, admin) = await OpenAsync();
        var email = NewEmail();
        api.Mailbox.Refuse(email);

        (await admin.PostAsJsonAsync("/api/app/invitations", new { email, role = "Employee" })).StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task An_expired_link_is_refused()
    {
        var (company, admin) = await OpenAsync();
        var token = await InviteAsync(admin, NewEmail());
        await api.InsideAsync(async services =>
        {
            var invitations = services.GetRequiredService<IRepository<CompanyInvitation, Guid>>();
            var invitation = await invitations.GetAsync(x => x.TokenHash == SecretToken.Hash(token));
            typeof(CompanyInvitation).GetProperty(nameof(CompanyInvitation.ExpiresAt))!.SetValue(invitation, DateTime.UtcNow.AddMinutes(-1));
            return await invitations.UpdateAsync(invitation);
        }, company.Id);

        (await SignUpAsync(token)).StatusCode.ShouldBe(HttpStatusCode.Gone);
        (await ItemsAsync(admin, "invitations")).Single().GetProperty("isExpired").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task An_existing_account_joins_only_with_its_own_invitation()
    {
        var (company, admin) = await OpenAsync();
        var invited = await api.OpenCompanyAsync();
        var other = await api.OpenCompanyAsync();
        var token = await InviteAsync(admin, invited.AdminEmail.ToUpperInvariant(), "PeopleOps");

        var wrong = await (await api.SignInAsync(other.AdminEmail)).PostAsJsonAsync(Acceptance, new { token });
        wrong.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await api.CreateClient().PostAsJsonAsync(Acceptance, new { token })).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        await ReadAsync(await (await api.SignInAsync(invited.AdminEmail)).PostAsJsonAsync(Acceptance, new { token }));
        (await MemberAsync(admin, invited.AdminEmail)).GetProperty("role").GetString().ShouldBe("PeopleOps");
    }

    [Fact]
    public async Task Members_and_invited_addresses_are_not_invited_twice()
    {
        var (company, admin) = await OpenAsync();
        var email = NewEmail();
        await InviteAsync(admin, email);

        (await admin.PostAsJsonAsync("/api/app/invitations", new { email = email.ToUpperInvariant(), role = "Employee" }))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await admin.PostAsJsonAsync("/api/app/invitations", new { email = company.AdminEmail, role = "Employee" }))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Someone_who_was_removed_can_be_invited_again()
    {
        var (company, admin) = await OpenAsync();
        var email = NewEmail();
        var team = await CreateUnitAsync(admin, "teams", "Destek");
        var memberId = await JoinAsync(admin, email, "PeopleOps");
        await admin.PostAsJsonAsync($"/api/app/teams/{team}/members", new { memberIds = new[] { memberId } });

        (await admin.DeleteAsync($"/api/app/members/{memberId}")).IsSuccessStatusCode.ShouldBeTrue();
        (await ItemsAsync(admin, $"members?filter={email}")).ShouldBeEmpty();
        (await ItemsAsync(admin, "teams")).Single().GetProperty("memberCount").GetInt32().ShouldBe(0);

        var token = await InviteAsync(admin, email);
        await ReadAsync(await (await api.SignInAsync(email)).PostAsJsonAsync(Acceptance, new { token }));
        (await MemberAsync(admin, email)).GetProperty("role").GetString().ShouldBe("Employee");
    }

    [Fact]
    public async Task People_are_added_to_and_removed_from_a_team()
    {
        var (_, admin) = await OpenAsync();
        var team = await CreateUnitAsync(admin, "teams", "Satış");
        var first = await JoinAsync(admin, NewEmail());
        var second = await JoinAsync(admin, NewEmail());

        // The second call names one who is in the team already.
        (await admin.PostAsJsonAsync($"/api/app/teams/{team}/members", new { memberIds = new[] { first } })).IsSuccessStatusCode.ShouldBeTrue();
        (await admin.PostAsJsonAsync($"/api/app/teams/{team}/members", new { memberIds = new[] { first, second } })).IsSuccessStatusCode.ShouldBeTrue();
        (await ItemsAsync(admin, $"members?teamId={team}")).Length.ShouldBe(2);

        (await admin.DeleteAsync($"/api/app/teams/{team}/members/{first}")).IsSuccessStatusCode.ShouldBeTrue();
        (await ItemsAsync(admin, $"members?teamId={team}")).Single().GetProperty("id").GetGuid().ShouldBe(second);
    }

    [Fact]
    public async Task Deleting_a_department_or_team_keeps_its_members()
    {
        var (_, admin) = await OpenAsync();
        var department = await CreateUnitAsync(admin, "departments", "Hukuk");
        var team = await CreateUnitAsync(admin, "teams", "Sözleşme");
        var email = NewEmail();
        var id = await JoinAsync(admin, email);
        (await admin.PutAsJsonAsync($"/api/app/members/{id}", new { role = "Employee", departmentId = department })).IsSuccessStatusCode.ShouldBeTrue();
        await admin.PostAsJsonAsync($"/api/app/teams/{team}/members", new { memberIds = new[] { id } });

        (await admin.DeleteAsync($"/api/app/departments/{department}")).IsSuccessStatusCode.ShouldBeTrue();
        (await admin.DeleteAsync($"/api/app/teams/{team}")).IsSuccessStatusCode.ShouldBeTrue();

        var member = await MemberAsync(admin, email);
        member.GetProperty("departmentId").ValueKind.ShouldBe(JsonValueKind.Null);
        member.GetProperty("teamIds").GetArrayLength().ShouldBe(0);
    }

    [Theory]
    [InlineData("departments")]
    [InlineData("teams")]
    public async Task A_name_is_used_once_per_company(string path)
    {
        var (_, admin) = await OpenAsync();
        var (_, otherAdmin) = await OpenAsync();
        var id = await CreateUnitAsync(admin, path, "Pazarlama");

        (await admin.PostAsJsonAsync($"/api/app/{path}", new { name = " pazarlama " })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await admin.PutAsJsonAsync($"/api/app/{path}/{id}", new { name = "PAZARLAMA" })).IsSuccessStatusCode.ShouldBeTrue();
        await CreateUnitAsync(otherAdmin, path, "Pazarlama");
    }

    [Fact]
    public async Task The_last_admin_stays()
    {
        var (company, admin) = await OpenAsync();
        var adminId = (await MemberAsync(admin, company.AdminEmail)).GetProperty("id").GetGuid();

        (await admin.DeleteAsync($"/api/app/members/{adminId}")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await admin.PutAsJsonAsync($"/api/app/members/{adminId}", new { role = "Employee" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        await JoinAsync(admin, NewEmail(), "CompanyAdmin");
        (await admin.PutAsJsonAsync($"/api/app/members/{adminId}", new { role = "Employee" })).IsSuccessStatusCode.ShouldBeTrue();
    }

    [Fact]
    public async Task Another_companys_people_and_units_cannot_be_reached()
    {
        var (_, admin) = await OpenAsync();
        var (_, stranger) = await OpenAsync();
        var team = await CreateUnitAsync(admin, "teams", "Gizli");
        var department = await CreateUnitAsync(admin, "departments", "Gizli");
        var member = await JoinAsync(admin, NewEmail());
        var strangerTeam = await CreateUnitAsync(stranger, "teams", "Kendi takımı");

        (await stranger.PutAsJsonAsync($"/api/app/members/{member}", new { role = "Employee" })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await stranger.DeleteAsync($"/api/app/members/{member}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await stranger.DeleteAsync($"/api/app/teams/{team}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await stranger.PostAsJsonAsync($"/api/app/teams/{strangerTeam}/members", new { memberIds = new[] { member } }))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await stranger.PostAsJsonAsync("/api/app/invitations", new { email = NewEmail(), role = "Employee", teamId = team }))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await stranger.PostAsJsonAsync("/api/app/invitations", new { email = NewEmail(), role = "Employee", departmentId = department }))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ItemsAsync(stranger, "members")).Length.ShouldBe(1);
        (await ItemsAsync(stranger, $"members?teamId={team}")).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("PeopleOps", HttpStatusCode.OK)]
    [InlineData("ReportViewer", HttpStatusCode.Forbidden)]
    [InlineData("Employee", HttpStatusCode.Forbidden)]
    public async Task Only_the_admin_manages_people(string role, HttpStatusCode reading)
    {
        var (company, admin) = await OpenAsync();
        var email = NewEmail();
        var id = await JoinAsync(admin, email, role);
        var client = await api.SignInAsync(email, company.Id);

        foreach (var path in new[] { "members", "teams", "departments" })
        {
            (await client.GetAsync($"/api/app/{path}")).StatusCode.ShouldBe(reading, path);
        }

        (await client.GetAsync("/api/app/invitations")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await client.PostAsJsonAsync("/api/app/invitations", new { email = NewEmail(), role = "CompanyAdmin" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await client.PutAsJsonAsync($"/api/app/members/{id}", new { role = "CompanyAdmin" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await client.PostAsJsonAsync("/api/app/teams", new { name = "Yetkisiz" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await client.PostAsJsonAsync("/api/app/departments", new { name = "Yetkisiz" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task An_unknown_role_is_a_bad_request()
    {
        var (_, admin) = await OpenAsync();

        (await admin.PostAsJsonAsync("/api/app/invitations", new { email = NewEmail(), role = 99 })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Putting_people_in_a_department_does_not_change_the_department()
    {
        var company = await api.OpenCompanyAsync();
        var admin = await api.SignInAsync(company.AdminEmail, company.Id);
        var id = await CreateUnitAsync(admin, "departments", "Yazılım");
        Task<string> StampAsync() => api.InsideAsync(
            async s => (await s.GetRequiredService<IRepository<Department, Guid>>().GetAsync(id)).ConcurrencyStamp, company.Id);
        var before = await StampAsync();

        (await SignUpAsync(await InviteAsync(admin, NewEmail(), departmentId: id))).StatusCode.ShouldBe(HttpStatusCode.OK);

        // A new stamp would refuse someone else who is being invited to it at the same moment.
        (await StampAsync()).ShouldBe(before);
    }
}

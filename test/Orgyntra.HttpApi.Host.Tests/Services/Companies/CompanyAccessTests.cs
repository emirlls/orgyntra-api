using System;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Orgyntra.Enums.Companies;
using Orgyntra.Infrastructure;
using Orgyntra.Permissions;
using Orgyntra.Repositories.CompanyMembers;
using Shouldly;
using Xunit;

namespace Orgyntra.Services.Companies;

public class CompanyAccessTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task The_admin_sees_and_renames_the_company()
    {
        var company = await api.OpenCompanyAsync();
        var client = await api.SignInAsync(company.AdminEmail, company.Id);

        var before = await client.GetFromJsonAsync<JsonElement>("/api/app/company");
        before.GetProperty("name").GetString().ShouldBe(company.Name);
        before.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()).ShouldContain(OrgyntraPermissions.Company.Manage);

        var newName = $"{company.Name} A.Ş.";
        (await client.PutAsJsonAsync("/api/app/company", new { name = newName })).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.GetFromJsonAsync<JsonElement>("/api/app/company")).GetProperty("name").GetString().ShouldBe(newName);
    }

    [Theory]
    [InlineData(CompanyRole.PeopleOps)]
    [InlineData(CompanyRole.ReportViewer)]
    [InlineData(CompanyRole.Employee)]
    public async Task Other_roles_see_the_company_but_cannot_rename_it(CompanyRole role)
    {
        var company = await api.OpenCompanyAsync();
        var person = await api.OpenCompanyAsync();
        await api.AddMemberAsync(company.Id, person.AdminId, role);
        var client = await api.SignInAsync(person.AdminEmail, company.Id);

        (await client.GetFromJsonAsync<JsonElement>("/api/app/company")).GetProperty("role").GetString().ShouldBe(role.ToString());
        (await client.PutAsJsonAsync("/api/app/company", new { name = "Ele geçirildi" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Naming_another_company_gives_no_access_to_it()
    {
        var mine = await api.OpenCompanyAsync();
        var theirs = await api.OpenCompanyAsync();
        var client = await api.SignInAsync(mine.AdminEmail, theirs.Id);

        (await client.GetAsync("/api/app/company")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await client.PutAsJsonAsync("/api/app/company", new { name = "Ele geçirildi" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await client.GetAsync($"/api/app/company?__tenant={theirs.Id}")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task A_removed_member_loses_access_with_the_token_they_have()
    {
        var company = await api.OpenCompanyAsync();
        var person = await api.OpenCompanyAsync();
        var member = await api.AddMemberAsync(company.Id, person.AdminId, CompanyRole.Employee);
        var client = await api.SignInAsync(person.AdminEmail, company.Id);
        (await client.GetAsync("/api/app/company")).StatusCode.ShouldBe(HttpStatusCode.OK);

        await api.InsideAsync(async services =>
        {
            var members = services.GetRequiredService<ICompanyMemberRepository>();
            var current = await members.GetAsync(member.Id);
            current.Deactivate();
            return await members.UpdateAsync(current);
        }, company.Id);

        (await client.GetAsync("/api/app/company")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var me = await client.GetFromJsonAsync<JsonElement>("/api/app/me");
        me.GetProperty("companies").EnumerateArray().Select(c => c.GetProperty("id").GetGuid()).ShouldBe([person.Id]);
    }

    [Theory]
    [InlineData("/api/app/me")]
    [InlineData("/api/app/company")]
    [InlineData("/api/app/platform/companies")]
    public async Task Without_signing_in_everything_is_refused(string path)
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Add("__tenant", (await api.OpenCompanyAsync()).Id.ToString());

        (await client.GetAsync(path)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task The_platform_admin_counts_companies_but_cannot_enter_one()
    {
        var company = await api.OpenCompanyAsync();
        var admin = await api.SignInAsync(ApiFactory.AdminEmail);

        var list = await admin.GetFromJsonAsync<JsonElement>($"/api/app/platform/companies?filter={Uri.EscapeDataString(company.Name)}");
        list.GetProperty("items").EnumerateArray().Single().GetProperty("memberCount").GetInt32().ShouldBe(1);

        var insideCompany = await api.SignInAsync(ApiFactory.AdminEmail, company.Id);
        (await insideCompany.GetAsync("/api/app/company")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task A_company_admin_has_no_platform_permission()
    {
        var company = await api.OpenCompanyAsync();

        (await (await api.SignInAsync(company.AdminEmail)).GetAsync("/api/app/platform/companies")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await (await api.SignInAsync(company.AdminEmail, company.Id)).GetAsync("/api/app/platform/companies")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Health_reports_the_database()
        => (await api.CreateClient().GetAsync("/health")).StatusCode.ShouldBe(HttpStatusCode.OK);
}

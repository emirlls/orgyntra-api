using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Volo.Abp.Identity;
using Volo.Abp.TenantManagement;
using Xunit;

namespace Orgyntra;

public class SignUpTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private Task<long> CountCompaniesAsync() => api.InsideAsync(s => s.GetRequiredService<ITenantRepository>().GetCountAsync());

    private Task<long> CountAccountsAsync() => api.InsideAsync(s => s.GetRequiredService<IIdentityUserRepository>().GetCountAsync());

    private static async Task<string> ErrorOfAsync(HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetRawText();

    [Fact]
    public async Task A_visitor_opens_a_company_and_signs_in_as_its_admin()
    {
        var company = await api.OpenCompanyAsync();

        var me = await (await api.SignInAsync(company.AdminEmail)).GetFromJsonAsync<JsonElement>("/api/app/me");

        me.GetProperty("isPlatformAdmin").GetBoolean().ShouldBeFalse();
        var mine = me.GetProperty("companies").EnumerateArray().Single();
        mine.GetProperty("id").GetGuid().ShouldBe(company.Id);
        mine.GetProperty("name").GetString().ShouldBe(company.Name);
        mine.GetProperty("role").GetString().ShouldBe("CompanyAdmin");
    }

    [Fact]
    public async Task An_address_has_one_account_whatever_its_case()
    {
        var company = await api.OpenCompanyAsync();
        var (companies, accounts) = (await CountCompaniesAsync(), await CountAccountsAsync());

        var response = await api.SignUpAsync("Başka Şirket", company.AdminEmail.ToUpperInvariant());

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ErrorOfAsync(response)).ShouldContain(ErrorCodes.EmailTaken);
        (await CountCompaniesAsync()).ShouldBe(companies);
        (await CountAccountsAsync()).ShouldBe(accounts);
    }

    [Fact]
    public async Task A_weak_password_is_refused_with_the_reason_and_leaves_nothing_behind()
    {
        var (companies, accounts) = (await CountCompaniesAsync(), await CountAccountsAsync());

        var response = await api.SignUpAsync("Zayıf Parola", "zayif@orgyntra.test", "kisa1");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ErrorOfAsync(response)).ShouldContain("10");
        (await CountCompaniesAsync()).ShouldBe(companies);
        (await CountAccountsAsync()).ShouldBe(accounts);
    }

    [Fact]
    public async Task A_used_company_name_is_refused()
    {
        var company = await api.OpenCompanyAsync();

        var response = await api.SignUpAsync($"  {company.Name} ", "ikinci@orgyntra.test");

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ErrorOfAsync(response)).ShouldContain(ErrorCodes.CompanyNameTaken);
    }

    [Theory]
    [InlineData("", "gecerli@orgyntra.test")]
    [InlineData("Şirket", "adres-degil")]
    public async Task Missing_or_malformed_input_is_a_bad_request(string companyName, string email)
        => (await api.SignUpAsync(companyName, email)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
}

public class ClosedSignUpTests(ClosedSignUpApiFactory api) : IClassFixture<ClosedSignUpApiFactory>
{
    [Fact]
    public async Task Nobody_opens_a_company_while_sign_up_is_closed()
    {
        var status = await api.CreateClient().GetFromJsonAsync<JsonElement>("/api/app/sign-up");
        status.GetProperty("isOpen").GetBoolean().ShouldBeFalse();

        var response = await api.SignUpAsync("Kapalı", "kapali@orgyntra.test");
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldContain(ErrorCodes.SignUpClosed);
    }
}

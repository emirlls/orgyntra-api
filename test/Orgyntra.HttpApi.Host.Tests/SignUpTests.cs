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
    public async Task An_address_with_an_account_is_told_so_only_by_mail()
    {
        var company = await api.OpenCompanyAsync();
        var fresh = "yeni-adres@orgyntra.test";
        // The link it used is gone, so nothing holds the second request back.
        var known = await api.RequestSignUpAsync(company.AdminEmail.ToUpperInvariant());
        var unknown = await api.RequestSignUpAsync(fresh);

        known.StatusCode.ShouldBe(unknown.StatusCode);
        (await known.Content.ReadAsStringAsync()).ShouldBe(await unknown.Content.ReadAsStringAsync());
        api.Mailbox.To(company.AdminEmail).Last().Text.ShouldNotContain("#");
        api.Mailbox.To(fresh).Single().Text.ShouldContain("/open-company#");
    }

    [Fact]
    public async Task A_link_opens_one_company()
    {
        await api.RequestSignUpAsync("tek@orgyntra.test");
        var token = api.Mailbox.TokenFor("tek@orgyntra.test");

        (await api.CompleteSignUpAsync(token, "Tek Şirket")).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await api.CompleteSignUpAsync(token, "İkinci Şirket")).StatusCode.ShouldBe(HttpStatusCode.Gone);
    }

    [Fact]
    public async Task Without_the_mail_no_account_is_opened()
        => (await api.CompleteSignUpAsync(new string('a', 64), "Uydurma")).StatusCode.ShouldBe(HttpStatusCode.Gone);

    [Fact]
    public async Task Asking_again_at_once_sends_no_second_mail()
    {
        await api.RequestSignUpAsync("sabirsiz@orgyntra.test");
        (await api.RequestSignUpAsync("sabirsiz@orgyntra.test")).IsSuccessStatusCode.ShouldBeTrue();

        api.Mailbox.To("sabirsiz@orgyntra.test").Count.ShouldBe(1);
    }

    [Fact]
    public async Task Mails_are_written_in_the_language_of_the_visitor()
    {
        foreach (var (language, subject) in new[] { ("tr", "Orgyntra’da şirketinizi açın"), ("en", "Open your company on Orgyntra") })
        {
            var client = api.CreateClient();
            client.DefaultRequestHeaders.Add("Accept-Language", language);
            await client.PostAsJsonAsync("/api/app/sign-up/request", new { email = $"dil-{language}@orgyntra.test" });
            api.Mailbox.To($"dil-{language}@orgyntra.test").Single().Subject.ShouldBe(subject);
        }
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
        // The link is still good for another try.
        (await api.CompleteSignUpAsync(api.Mailbox.TokenFor("zayif@orgyntra.test"), "Zayıf Parola")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task A_used_company_name_is_refused()
    {
        var company = await api.OpenCompanyAsync();

        var response = await api.SignUpAsync($"  {company.Name} ", "ikinci@orgyntra.test");

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ErrorOfAsync(response)).ShouldContain(ErrorCodes.CompanyNameTaken);
    }

    [Fact]
    public async Task Missing_or_malformed_input_is_a_bad_request()
    {
        (await api.SignUpAsync("", "gecerli@orgyntra.test")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await api.RequestSignUpAsync("adres-degil")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}

public class ClosedSignUpTests(ClosedSignUpApiFactory api) : IClassFixture<ClosedSignUpApiFactory>
{
    [Fact]
    public async Task Nobody_opens_a_company_while_sign_up_is_closed()
    {
        var status = await api.CreateClient().GetFromJsonAsync<JsonElement>("/api/app/sign-up");
        status.GetProperty("isOpen").GetBoolean().ShouldBeFalse();

        var response = await api.RequestSignUpAsync("kapali@orgyntra.test");
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldContain(ErrorCodes.SignUpClosed);
        api.Mailbox.To("kapali@orgyntra.test").ShouldBeEmpty();
    }
}

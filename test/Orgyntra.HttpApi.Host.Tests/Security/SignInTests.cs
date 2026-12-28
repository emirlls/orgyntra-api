using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Orgyntra.EntityFrameworkCore;
using Orgyntra.Infrastructure;
using Shouldly;
using Volo.Abp.EntityFrameworkCore;
using Xunit;

namespace Orgyntra.Security;

public class SignInTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private async Task<(HttpStatusCode Status, string Body)> TryAsync(string email, string password)
    {
        var response = await api.CreateClient().PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password", ["client_id"] = AuthNames.WebClient, ["scope"] = AuthNames.Scope, ["username"] = email, ["password"] = password
        }));
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task An_unknown_address_a_wrong_password_and_a_locked_account_get_the_same_answer()
    {
        var email = (await api.OpenCompanyAsync()).AdminEmail;
        var unknown = await TryAsync("yok@orgyntra.test", "yanlis-parola-1");
        unknown.Status.ShouldBe(HttpStatusCode.BadRequest);
        for (var i = 0; i < 6; i++)
        {
            (await TryAsync(email, "yanlis-parola-1")).ShouldBe(unknown);
        }

        // Locked by now, for the right password too.
        (await TryAsync(email, ApiFactory.Password)).ShouldBe(unknown);
    }

    [Fact]
    public async Task Signing_in_leaves_no_time_or_address_behind()
    {
        var company = await api.OpenCompanyAsync();
        await TryAsync(company.AdminEmail, "yanlis-parola-1");
        await api.SignInAsync(company.AdminEmail);

        await api.InsideAsync(async services =>
        {
            var database = await services.GetRequiredService<IDbContextProvider<OrgyntraDbContext>>().GetDbContextAsync();
            (await database.SecurityLogs.CountAsync()).ShouldBe(0);
            (await database.Sessions.CountAsync()).ShouldBe(0);
            (await database.Users.SingleAsync(u => u.Id == company.AdminId)).LastSignInTime.ShouldBeNull();
            return true;
        });
    }

    [Fact]
    public async Task Answers_are_not_kept_by_browsers()
    {
        var company = await api.OpenCompanyAsync();
        var response = await (await api.SignInAsync(company.AdminEmail, company.Id)).GetAsync("/api/app/my-surveys");
        response.Headers.CacheControl!.NoStore.ShouldBeTrue();
        response.Headers.GetValues("X-Content-Type-Options").ShouldBe(["nosniff"]);
    }
}

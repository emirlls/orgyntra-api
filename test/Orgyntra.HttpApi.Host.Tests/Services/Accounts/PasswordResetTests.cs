using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Orgyntra.DomainServices.Accounts;
using Orgyntra.Entities.EmailTickets;
using Orgyntra.Infrastructure;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Orgyntra.Services.Accounts;

public class PasswordResetTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private const string NewPassword = "yeni-parola-2027";

    private Task<HttpResponseMessage> RequestAsync(string email)
        => api.CreateClient().PostAsJsonAsync("/api/app/password-reset/request", new { email });

    private Task<HttpResponseMessage> ResetAsync(string token, string password)
        => api.CreateClient().PostAsJsonAsync("/api/app/password-reset", new { token, password });

    private Task<HttpResponseMessage> TokenAsync(Dictionary<string, string> form)
    {
        form["client_id"] = AuthNames.WebClient;
        return api.CreateClient().PostAsync("/connect/token", new FormUrlEncodedContent(form));
    }

    private Task<HttpResponseMessage> PasswordAsync(string email, string password) => TokenAsync(new()
    {
        ["grant_type"] = "password", ["scope"] = $"{AuthNames.Scope} offline_access", ["username"] = email, ["password"] = password
    });

    [Fact]
    public async Task The_link_sets_the_password_once_and_ends_other_sessions()
    {
        var company = await api.OpenCompanyAsync();
        var session = await (await PasswordAsync(company.AdminEmail, ApiFactory.Password)).Content.ReadFromJsonAsync<JsonElement>();
        (await RequestAsync(company.AdminEmail)).IsSuccessStatusCode.ShouldBeTrue();
        var token = api.Mailbox.TokenFor(company.AdminEmail);

        (await ResetAsync(token, "kisa1")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ResetAsync(token, NewPassword)).IsSuccessStatusCode.ShouldBeTrue();
        (await ResetAsync(token, "baska-parola-1")).StatusCode.ShouldBe(HttpStatusCode.Gone);

        (await PasswordAsync(company.AdminEmail, ApiFactory.Password)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await PasswordAsync(company.AdminEmail, NewPassword)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await TokenAsync(new() { ["grant_type"] = "refresh_token", ["refresh_token"] = session.GetProperty("refresh_token").GetString()! }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task An_unknown_address_gets_the_same_answer_and_no_mail()
    {
        var company = await api.OpenCompanyAsync();

        var unknown = await RequestAsync("yok@orgyntra.test");

        unknown.StatusCode.ShouldBe((await RequestAsync(company.AdminEmail)).StatusCode);
        api.Mailbox.To("yok@orgyntra.test").ShouldBeEmpty();
    }

    [Fact]
    public async Task A_mail_that_fails_does_not_give_the_account_away()
    {
        var company = await api.OpenCompanyAsync();
        api.Mailbox.Refuse(company.AdminEmail);

        (await RequestAsync(company.AdminEmail)).IsSuccessStatusCode.ShouldBeTrue();
    }

    [Fact]
    public async Task An_old_link_does_not_work_and_is_deleted()
    {
        await api.RequestSignUpAsync("gec@orgyntra.test");
        await api.InsideAsync(async services =>
        {
            var tickets = services.GetRequiredService<IRepository<EmailTicket, Guid>>();
            var ticket = await tickets.GetAsync(x => x.Email == "gec@orgyntra.test");
            typeof(EmailTicket).GetProperty(nameof(EmailTicket.IssuedAt))!.SetValue(ticket, DateTime.UtcNow.AddHours(-25));
            return await tickets.UpdateAsync(ticket);
        });

        (await api.CompleteSignUpAsync(api.Mailbox.TokenFor("gec@orgyntra.test"), "Geç")).StatusCode.ShouldBe(HttpStatusCode.Gone);

        await api.InsideAsync(async services =>
        {
            await services.GetRequiredService<EmailTickets>().DeleteExpiredAsync();
            return true;
        });
        (await api.InsideAsync(s => s.GetRequiredService<IRepository<EmailTicket, Guid>>().CountAsync(x => x.Email == "gec@orgyntra.test"))).ShouldBe(0);
    }

    [Fact]
    public async Task A_sign_up_link_does_not_reset_a_password()
    {
        await api.RequestSignUpAsync("baska-amac@orgyntra.test");

        (await ResetAsync(api.Mailbox.TokenFor("baska-amac@orgyntra.test"), NewPassword)).StatusCode.ShouldBe(HttpStatusCode.Gone);
    }
}

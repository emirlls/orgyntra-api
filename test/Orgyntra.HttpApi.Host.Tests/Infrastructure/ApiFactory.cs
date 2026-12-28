using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Orgyntra.Data;
using Orgyntra.DomainServices.Insights;
using Orgyntra.Entities.CompanyMembers;
using Orgyntra.EntityFrameworkCore;
using Orgyntra.Enums.Companies;
using Orgyntra.Mailing;
using Orgyntra.Repositories.CompanyMembers;
using Shouldly;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Xunit;

namespace Orgyntra.Infrastructure;

/// <summary>The real API behind HTTP, on an in-memory SQLite database instead of PostgreSQL.</summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "platform@orgyntra.test";
    public const string Password = "uzun-parola-2026";

    private readonly SqliteConnection _connection = new AbpUnitTestSqliteConnection("Data Source=:memory:");

    public TestMailbox Mailbox { get; } = new();

    public TestInsightModel Model { get; } = new();

    protected virtual bool SignUpIsOpen => true;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("SignUp:IsOpen", SignUpIsOpen.ToString());
        builder.UseSetting("Seed:AdminEmail", AdminEmail);
        builder.UseSetting("Seed:AdminPassword", Password);
        builder.UseSetting("RequestLimits:SignUpsPerHour", "1000");
        builder.UseSetting("RequestLimits:SignInsPerMinute", "1000");
        builder.UseSetting("RequestLimits:AcceptancesPerMinute", "1000");
        builder.UseSetting("RequestLimits:InvitationsPerHour", "1000");
        builder.UseSetting("RequestLimits:PasswordResetsPerHour", "1000");
        builder.ConfigureTestServices(services =>
        {
            services.Configure<AbpDbContextOptions>(options => options.Configure(context => context.DbContextOptions.UseSqlite(_connection)));
            services.AddSingleton<IMailer>(Mailbox);
            services.AddSingleton<IInsightModel>(Model);
            services.Configure<AbpBackgroundWorkerOptions>(options => options.IsEnabled = false);
            services.AddAlwaysDisableUnitOfWorkTransaction();
        });
    }

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        await using (var database = new OrgyntraDbContext(new DbContextOptionsBuilder<OrgyntraDbContext>().UseSqlite(_connection).Options))
        {
            await database.Database.EnsureCreatedAsync();
        }

        await Services.GetRequiredService<DatabaseInitializer>().SeedAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _connection.DisposeAsync();
    }

    /// <summary>Runs code inside the application, for states the API cannot produce yet.</summary>
    public async Task<T> InsideAsync<T>(Func<IServiceProvider, Task<T>> action, Guid? companyId = null)
    {
        using var scope = Services.CreateScope();
        using var company = scope.ServiceProvider.GetRequiredService<ICurrentTenant>().Change(companyId);
        using var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>().Begin();
        var result = await action(scope.ServiceProvider);
        await unitOfWork.CompleteAsync();
        return result;
    }

    public Task<CompanyMember> AddMemberAsync(Guid companyId, Guid userId, CompanyRole role)
        => InsideAsync(services => services.GetRequiredService<ICompanyMemberRepository>()
            .InsertAsync(new CompanyMember(Guid.NewGuid(), companyId, userId, role)), companyId);

    public Task<HttpResponseMessage> RequestSignUpAsync(string email)
        => CreateClient().PostAsJsonAsync("/api/app/sign-up/request", new { email });

    /// <summary>Asks for the link, takes it from the mailbox and opens the company with it.</summary>
    public async Task<HttpResponseMessage> SignUpAsync(string companyName, string email, string password = Password)
    {
        (await RequestSignUpAsync(email)).IsSuccessStatusCode.ShouldBeTrue();
        return await CompleteSignUpAsync(Mailbox.TokenFor(email), companyName, password);
    }

    public Task<HttpResponseMessage> CompleteSignUpAsync(string token, string companyName, string password = Password)
        => CreateClient().PostAsJsonAsync("/api/app/sign-up", new { token, companyName, name = "Ayşe", surname = "Yılmaz", password });

    public async Task<HttpClient> SignInAsync(string email, Guid? companyId = null, string password = Password)
    {
        var client = CreateClient();
        var response = await client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = AuthNames.WebClient,
            ["scope"] = $"{AuthNames.Scope} offline_access",
            ["username"] = email,
            ["password"] = password
        }));
        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.ShouldBe(HttpStatusCode.OK, body);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", JsonDocument.Parse(body).RootElement.GetProperty("access_token").GetString());
        if (companyId is not null)
        {
            client.DefaultRequestHeaders.Add("__tenant", companyId.ToString());
        }

        return client;
    }

    /// <summary>A new company with its administrator.</summary>
    public async Task<TestCompany> OpenCompanyAsync()
    {
        var unique = Guid.NewGuid().ToString("N")[..8];
        var email = $"admin-{unique}@orgyntra.test";
        var response = await SignUpAsync($"Şirket {unique}", email);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        var companyId = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("companyId").GetGuid();
        var me = await (await SignInAsync(email)).GetFromJsonAsync<JsonElement>("/api/app/me");
        return new TestCompany(companyId, $"Şirket {unique}", email, me.GetProperty("id").GetGuid());
    }
}

using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Orgyntra.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;

namespace Orgyntra.Data;

/// <summary>Brings the database up to date and adds the platform administrator and the sign-in clients once.</summary>
public class DatabaseInitializer : ITransientDependency
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IConfiguration _configuration;

    public DatabaseInitializer(IServiceScopeFactory scopes, IConfiguration configuration)
    {
        _scopes = scopes;
        _configuration = configuration;
    }

    public async Task MigrateAsync()
    {
        using var scope = _scopes.CreateScope();
        await scope.ServiceProvider.GetRequiredService<OrgyntraDbContext>().Database.MigrateAsync();
    }

    public async Task SeedAsync()
    {
        using var scope = _scopes.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IDataSeeder>().SeedAsync(new DataSeedContext()
            .WithProperty(IdentityDataSeedContributor.AdminEmailPropertyName, Required("Seed:AdminEmail"))
            .WithProperty(IdentityDataSeedContributor.AdminPasswordPropertyName, Required("Seed:AdminPassword")));
    }

    private string Required(string key)
        => _configuration[key] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"{key} is not set (environment variable {key.Replace(":", "__")}).");
}

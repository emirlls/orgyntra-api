using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Orgyntra.EntityFrameworkCore;

/// <summary>
/// For <c>dotnet ef</c> only. Adding a migration never connects, so the fallback names no real server; applying one
/// needs <c>ConnectionStrings__Default</c>.
/// </summary>
public class OrgyntraDbContextFactory : IDesignTimeDbContextFactory<OrgyntraDbContext>
{
    public OrgyntraDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default") ?? "Host=design-time-only";
        return new OrgyntraDbContext(new DbContextOptionsBuilder<OrgyntraDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable(OrgyntraDbContext.MigrationsTable))
            .Options);
    }
}

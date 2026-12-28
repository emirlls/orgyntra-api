using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Orgyntra.EntityFrameworkCore;
using Orgyntra.Enums.Surveys;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Repositories.Companies;

public class EfCoreCompanyUsageRepository : ICompanyUsageRepository, ITransientDependency
{
    private readonly IDbContextProvider<OrgyntraDbContext> _databases;
    private readonly IDataFilter _dataFilter;

    public EfCoreCompanyUsageRepository(IDbContextProvider<OrgyntraDbContext> databases, IDataFilter dataFilter)
    {
        _databases = databases;
        _dataFilter = dataFilter;
    }

    public async Task<Dictionary<Guid, CompanyUsage>> GetAsync(
        IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken = default)
    {
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var database = await _databases.GetDbContextAsync();
            var members = await database.CompanyMembers
                .Where(m => m.IsActive && m.TenantId != null && companyIds.Contains(m.TenantId.Value))
                .GroupBy(m => m.TenantId!.Value)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);
            var surveys = await database.Surveys
                .Where(s => s.Status != SurveyStatus.Draft && s.TenantId != null && companyIds.Contains(s.TenantId.Value))
                .GroupBy(s => s.TenantId!.Value)
                .Select(g => new { g.Key, Count = g.Count(), Responses = g.Sum(s => s.ResponseCount ?? 0) })
                .ToDictionaryAsync(x => x.Key, cancellationToken);

            return members.Keys.Union(surveys.Keys).ToDictionary(id => id, id => new CompanyUsage(
                members.GetValueOrDefault(id), surveys.GetValueOrDefault(id)?.Count ?? 0, surveys.GetValueOrDefault(id)?.Responses ?? 0));
        }
    }

    public async Task<PlatformUsage> GetTotalAsync(CancellationToken cancellationToken = default)
    {
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var database = await _databases.GetDbContextAsync();
            var surveys = database.Surveys.Where(s => s.Status != SurveyStatus.Draft);
            return new PlatformUsage(
                await database.Tenants.CountAsync(cancellationToken),
                await database.CompanySuspensions.CountAsync(cancellationToken),
                await database.CompanyMembers.CountAsync(m => m.IsActive, cancellationToken),
                await surveys.CountAsync(cancellationToken),
                await surveys.SumAsync(s => s.ResponseCount ?? 0, cancellationToken));
        }
    }
}

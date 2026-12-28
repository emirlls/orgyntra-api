using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Orgyntra.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Companies;

public class EfCoreCompanyMemberRepository : EfCoreRepository<OrgyntraDbContext, CompanyMember, Guid>, ICompanyMemberRepository
{
    public EfCoreCompanyMemberRepository(IDbContextProvider<OrgyntraDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public async Task<CompanyMember?> FindActiveAsync(Guid companyId, Guid userId, CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetDbSetAsync()).AsNoTracking()
                .FirstOrDefaultAsync(x => x.TenantId == companyId && x.UserId == userId && x.IsActive, GetCancellationToken(cancellationToken));
        }
    }

    public async Task<List<CompanyMember>> GetActiveOfUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetDbSetAsync()).AsNoTracking()
                .Where(x => x.UserId == userId && x.IsActive).ToListAsync(GetCancellationToken(cancellationToken));
        }
    }

    public async Task<Dictionary<Guid, int>> CountActiveAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetDbSetAsync())
                .Where(x => x.IsActive && x.TenantId != null && companyIds.Contains(x.TenantId.Value))
                .GroupBy(x => x.TenantId!.Value)
                .Select(g => new { CompanyId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CompanyId, x => x.Count, GetCancellationToken(cancellationToken));
        }
    }
}

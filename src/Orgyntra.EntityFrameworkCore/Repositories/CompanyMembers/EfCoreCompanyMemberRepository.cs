using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Orgyntra.Entities.CompanyMembers;
using Orgyntra.EntityFrameworkCore;
using Orgyntra.Enums.Companies;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Repositories.CompanyMembers;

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

    public async Task<CompanyMember?> FindOfUserAsync(Guid companyId, Guid userId, CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetDbSetAsync())
                .FirstOrDefaultAsync(x => x.TenantId == companyId && x.UserId == userId, GetCancellationToken(cancellationToken));
        }
    }

    public async Task<bool> HasOtherAdminAsync(Guid companyId, Guid memberId, CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetDbSetAsync()).AnyAsync(
                x => x.TenantId == companyId && x.Id != memberId && x.IsActive && x.Role == CompanyRole.CompanyAdmin,
                GetCancellationToken(cancellationToken));
        }
    }

    public async Task<(int Total, List<MemberProfile> Page)> GetProfilesAsync(
        Guid companyId, MemberFilter filter, int skip, int take, CancellationToken cancellationToken = default)
    {
        cancellationToken = GetCancellationToken(cancellationToken);
        // Accounts belong to no company, so the filter is off and the company is named here instead.
        using (DataFilter.Disable<IMultiTenant>())
        {
            var database = await GetDbContextAsync();
            var query =
                from member in database.CompanyMembers.AsNoTracking()
                join user in database.Users on member.UserId equals user.Id
                where member.TenantId == companyId && member.IsActive
                select new { member, user };

            if (filter.DepartmentId is { } departmentId)
            {
                query = query.Where(x => x.member.DepartmentId == departmentId);
            }

            if (filter.TeamId is { } teamId)
            {
                query = query.Where(x => database.TeamMembers.Any(t => t.TeamId == teamId && t.MemberId == x.member.Id));
            }

            if (filter.MemberIds is { } memberIds)
            {
                query = query.Where(x => memberIds.Contains(x.member.Id));
            }

            if (!string.IsNullOrWhiteSpace(filter.Text))
            {
                var text = filter.Text.Trim().ToLower();
                query = query.Where(x => (x.user.Name + " " + x.user.Surname).ToLower().Contains(text) || x.user.Email.ToLower().Contains(text));
            }

            var total = await query.CountAsync(cancellationToken);
            var page = await query
                .OrderBy(x => x.user.Name).ThenBy(x => x.user.Surname).ThenBy(x => x.member.Id)
                .Skip(skip).Take(take)
                .Select(x => new MemberProfile(
                    x.member.Id, x.user.Name, x.user.Surname, x.user.Email, x.member.Role, x.member.DepartmentId))
                .ToListAsync(cancellationToken);
            return (total, page);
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

    public async Task<List<string>> GetNameWordsAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            var database = await GetDbContextAsync();
            var names = await (
                from member in database.CompanyMembers
                join user in database.Users on member.UserId equals user.Id
                where member.TenantId == companyId
                select user.Name + " " + user.Surname).Distinct().ToListAsync(GetCancellationToken(cancellationToken));
            return names.SelectMany(n => n.Split([' ', '-', '.'], StringSplitOptions.RemoveEmptyEntries)).Distinct().ToList();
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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Orgyntra.Entities.AuditEntries;
using Orgyntra.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Repositories.AuditEntries;

public class EfCoreAuditEntryRepository : EfCoreRepository<OrgyntraDbContext, AuditEntry, Guid>, IAuditEntryRepository
{
    public EfCoreAuditEntryRepository(IDbContextProvider<OrgyntraDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public async Task<(int Total, List<AuditLine> Page)> GetPageAsync(
        Guid? companyId, int skip, int take, CancellationToken cancellationToken = default)
    {
        cancellationToken = GetCancellationToken(cancellationToken);
        // Accounts belong to no company, so the filter is off and the company is named here instead.
        using (DataFilter.Disable<IMultiTenant>())
        {
            var database = await GetDbContextAsync();
            var entries = database.AuditEntries.AsNoTracking().Where(x => x.TenantId == companyId);
            var total = await entries.CountAsync(cancellationToken);
            var page = await (
                from entry in entries.OrderByDescending(x => x.OccurredAt).ThenByDescending(x => x.Id).Skip(skip).Take(take)
                join a in database.Users on entry.ActorId equals (Guid?)a.Id into actors
                from actor in actors.DefaultIfEmpty()
                join s in database.Users on entry.SubjectUserId equals (Guid?)s.Id into subjects
                from subject in subjects.DefaultIfEmpty()
                orderby entry.OccurredAt descending, entry.Id descending
                select new AuditLine(
                    entry.Id, entry.OccurredAt, entry.Action, entry.ActorId,
                    actor == null ? null : actor.Name + " " + actor.Surname,
                    companyId != null && entry.ActorId != null
                        && !database.CompanyMembers.Any(m => m.TenantId == companyId && m.UserId == entry.ActorId),
                    entry.Subject,
                    subject == null ? null : subject.Name + " " + subject.Surname,
                    entry.Role)).ToListAsync(cancellationToken);
            return (total, page);
        }
    }

    public async Task DeleteBeforeAsync(DateTime time, CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            await (await GetDbSetAsync()).Where(x => x.OccurredAt < time).ExecuteDeleteAsync(GetCancellationToken(cancellationToken));
        }
    }
}

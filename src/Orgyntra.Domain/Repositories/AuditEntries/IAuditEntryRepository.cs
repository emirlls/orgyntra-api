using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Orgyntra.Entities.AuditEntries;
using Volo.Abp.Domain.Repositories;

namespace Orgyntra.Repositories.AuditEntries;

public interface IAuditEntryRepository : IRepository<AuditEntry, Guid>
{
    /// <summary>The newest first, of exactly this company, or of the platform when there is none.</summary>
    Task<(int Total, List<AuditLine> Page)> GetPageAsync(Guid? companyId, int skip, int take, CancellationToken cancellationToken = default);

    /// <summary>Of every company and of the platform.</summary>
    Task DeleteBeforeAsync(DateTime time, CancellationToken cancellationToken = default);
}

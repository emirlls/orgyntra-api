using System;
using System.Threading;
using System.Threading.Tasks;
using Orgyntra.Entities.PendingResponses;
using Volo.Abp.Domain.Repositories;

namespace Orgyntra.Repositories.PendingResponses;

public interface IPendingResponseRepository : IRepository<PendingResponse, Guid>
{
    /// <summary>Deleted rows stay in the database's files for a while; this clears those that tied answers to people.</summary>
    Task PurgeDeletedAsync(CancellationToken cancellationToken = default);
}

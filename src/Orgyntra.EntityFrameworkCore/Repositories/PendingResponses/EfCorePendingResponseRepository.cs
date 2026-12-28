using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Orgyntra.Entities.PendingResponses;
using Orgyntra.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Orgyntra.Repositories.PendingResponses;

public class EfCorePendingResponseRepository : EfCoreRepository<OrgyntraDbContext, PendingResponse, Guid>, IPendingResponseRepository
{
    public EfCorePendingResponseRepository(IDbContextProvider<OrgyntraDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public async Task PurgeDeletedAsync(CancellationToken cancellationToken = default)
    {
        var database = (await GetDbContextAsync()).Database;
        if (database.IsNpgsql())
        {
            await database.ExecuteSqlRawAsync("VACUUM pending_responses, survey_secrets, survey_invitations", GetCancellationToken(cancellationToken));
        }
    }
}

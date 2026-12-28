using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Orgyntra.Entities.AnalysisRuns;
using Orgyntra.EntityFrameworkCore;
using Orgyntra.Enums.Insights;
using Orgyntra.Repositories.Surveys;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Repositories.AnalysisRuns;

public class EfCoreAnalysisRunRepository : EfCoreRepository<OrgyntraDbContext, AnalysisRun, Guid>, IAnalysisRunRepository
{
    public EfCoreAnalysisRunRepository(IDbContextProvider<OrgyntraDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public async Task<List<DueSurvey>> GetDueAsync(DateTime now, CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetDbSetAsync())
                .Where(x => x.Status == AnalysisStatus.Waiting && x.NextAttemptAt <= now)
                .OrderBy(x => x.NextAttemptAt)
                .Select(x => new DueSurvey(x.Id, x.TenantId!.Value))
                .ToListAsync(GetCancellationToken(cancellationToken));
        }
    }
}

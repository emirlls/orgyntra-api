using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Orgyntra.Entities.AnalysisRuns;
using Orgyntra.Repositories.Surveys;
using Volo.Abp.Domain.Repositories;

namespace Orgyntra.Repositories.AnalysisRuns;

public interface IAnalysisRunRepository : IRepository<AnalysisRun, Guid>
{
    /// <summary>Of every company, the one that has waited longest first.</summary>
    Task<List<DueSurvey>> GetDueAsync(DateTime now, CancellationToken cancellationToken = default);
}

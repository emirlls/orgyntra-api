using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Orgyntra.Surveys;

public sealed record DueSurvey(Guid Id, Guid CompanyId);

public interface ISurveyRepository : IRepository<Survey, Guid>
{
    /// <summary>
    /// Holds the survey until the transaction ends. Many can answer at once; closing it is exclusive. To be called
    /// before the survey is read.
    /// </summary>
    Task LockAsync(Guid surveyId, bool exclusive, CancellationToken cancellationToken = default);

    /// <summary>Active members invited in any way; each counts once.</summary>
    Task<int> CountInvitedAsync(Guid surveyId, CancellationToken cancellationToken = default);

    Task<bool> IsInvitedAsync(Guid surveyId, Guid memberId, CancellationToken cancellationToken = default);

    /// <summary>Surveys the member may answer now, the one that ends first on top. Without questions.</summary>
    Task<List<Survey>> GetOpenForAsync(Guid memberId, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>In whatever company it is.</summary>
    Task<Survey?> FindByInviteCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>Published surveys of all companies whose time is over.</summary>
    Task<List<DueSurvey>> GetDueAsync(DateTime now, CancellationToken cancellationToken = default);
}

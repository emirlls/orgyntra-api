using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Orgyntra.Constants;
using Orgyntra.DomainServices.Audit;
using Orgyntra.DomainServices.Insights;
using Orgyntra.DomainServices.Participation;
using Orgyntra.DomainServices.Responses;
using Orgyntra.Entities.Departments;
using Orgyntra.Entities.SurveyInvitations;
using Orgyntra.Enums.Audit;
using Orgyntra.Enums.Surveys;
using Orgyntra.Repositories.PendingResponses;
using Orgyntra.Repositories.Surveys;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Uow;

namespace Orgyntra.DomainServices.Surveys;

/// <summary>Opens and closes surveys.</summary>
public class SurveyDesk : DomainService
{
    private readonly ISurveyRepository _surveys;
    private readonly IRepository<SurveyInvitation, Guid> _invitations;
    private readonly IRepository<Department, Guid> _departments;
    private readonly ParticipationDesk _participation;
    private readonly ResponseDesk _responses;
    private readonly AnalysisQueue _analysisQueue;
    private readonly IPendingResponseRepository _pending;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly AuditTrail _audit;

    public SurveyDesk(
        ISurveyRepository surveys,
        IRepository<SurveyInvitation, Guid> invitations,
        IRepository<Department, Guid> departments,
        ParticipationDesk participation,
        ResponseDesk responses,
        AnalysisQueue analysisQueue,
        IPendingResponseRepository pending,
        IUnitOfWorkManager unitOfWorkManager,
        AuditTrail audit)
    {
        _surveys = surveys;
        _invitations = invitations;
        _departments = departments;
        _participation = participation;
        _responses = responses;
        _analysisQueue = analysisQueue;
        _pending = pending;
        _unitOfWorkManager = unitOfWorkManager;
        _audit = audit;
    }

    public async Task PublishAsync(Guid surveyId)
    {
        var survey = await _surveys.GetAsync(surveyId);
        survey.Publish(Clock.Now);
        if (survey.InviteCode is null && await _surveys.CountInvitedAsync(surveyId) == 0)
        {
            throw new BusinessException(ErrorCodes.SurveyWithoutInvitees);
        }

        await _surveys.UpdateAsync(survey, autoSave: true);
        await _participation.CreateSecretAsync(surveyId);
        await _audit.RecordAsync(AuditAction.SurveyPublished, survey.Title);
    }

    /// <summary>
    /// Keeps counts and loose comments. In one transaction it forgets who gave which answer, what led from accounts to
    /// answers and who came by the link.
    /// </summary>
    public async Task CloseAsync(Guid surveyId)
    {
        await _surveys.LockAsync(surveyId, exclusive: true);
        var survey = await _surveys.GetAsync(surveyId);
        survey.Require(SurveyStatus.Published);
        var departments = (await _departments.GetListAsync()).ToDictionary(d => d.Id, d => d.Name);
        survey.Close(await _surveys.CountInvitedAsync(surveyId), await _responses.FinishAsync(survey, departments), Clock.Now);
        await _participation.ForgetSecretAsync(surveyId);
        await _surveys.UpdateAsync(survey, autoSave: true);
        await _invitations.DeleteAsync(x => x.SurveyId == surveyId && x.Audience == SurveyAudience.Link, autoSave: true);
        await _analysisQueue.AddAsync(surveyId);
        await _audit.RecordAsync(AuditAction.SurveyClosed, survey.Title);
        _unitOfWorkManager.Current?.OnCompleted(PurgeAsync);
    }

    /// <summary>After the transaction: the closing stands even when this fails, and it is repeated every hour.</summary>
    private async Task PurgeAsync()
    {
        try
        {
            using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
            await _pending.PurgeDeletedAsync();
            await unitOfWork.CompleteAsync();
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Deleted responses are still in the database's files.");
        }
    }
}

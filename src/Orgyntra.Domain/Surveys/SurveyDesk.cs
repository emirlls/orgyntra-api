using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Orgyntra.Companies;
using Orgyntra.Participation;
using Orgyntra.Responses;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace Orgyntra.Surveys;

/// <summary>Opens and closes surveys and decides who may take part.</summary>
public class SurveyDesk : DomainService
{
    private readonly ISurveyRepository _surveys;
    private readonly IRepository<SurveyInvitation, Guid> _invitations;
    private readonly ICompanyMemberRepository _members;
    private readonly IRepository<Team, Guid> _teams;
    private readonly IRepository<Department, Guid> _departments;
    private readonly ParticipationDesk _participation;
    private readonly ResponseDesk _responses;
    private readonly IPendingResponseRepository _pending;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public SurveyDesk(
        ISurveyRepository surveys,
        IRepository<SurveyInvitation, Guid> invitations,
        ICompanyMemberRepository members,
        IRepository<Team, Guid> teams,
        IRepository<Department, Guid> departments,
        ParticipationDesk participation,
        ResponseDesk responses,
        IPendingResponseRepository pending,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _surveys = surveys;
        _invitations = invitations;
        _members = members;
        _teams = teams;
        _departments = departments;
        _participation = participation;
        _responses = responses;
        _pending = pending;
        _unitOfWorkManager = unitOfWorkManager;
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

    /// <summary>Adds to those invited already; also while the survey is open.</summary>
    public async Task InviteAsync(Guid surveyId, bool everyone, IReadOnlyCollection<Guid> teamIds, IReadOnlyCollection<Guid> memberIds)
    {
        var survey = await GetToInviteAsync(surveyId);
        var present = await _invitations.GetListAsync(x => x.SurveyId == surveyId);
        var added = new List<SurveyInvitation>();

        if (everyone && present.All(x => x.Audience != SurveyAudience.Everyone))
        {
            added.Add(SurveyInvitation.ForEveryone(survey));
        }

        // Counted through the company filter, so another company's teams and members are missing.
        var teams = teamIds.Distinct().ToList();
        if (await _teams.CountAsync(x => teams.Contains(x.Id)) != teams.Count)
        {
            throw new EntityNotFoundException(typeof(Team));
        }

        var members = memberIds.Distinct().ToList();
        if (await _members.CountAsync(x => members.Contains(x.Id) && x.IsActive) != members.Count)
        {
            throw new EntityNotFoundException(typeof(CompanyMember));
        }

        added.AddRange(teams.Except(present.Where(x => x.TeamId != null).Select(x => x.TeamId!.Value))
            .Select(id => SurveyInvitation.ForTeam(survey, id)));

        // Someone who came by the link and is now chosen by name has one invitation, the one by name.
        var byLink = present.Where(x => x.Audience == SurveyAudience.Link && members.Contains(x.MemberId!.Value)).ToList();
        await _invitations.DeleteManyAsync(byLink, autoSave: true);
        added.AddRange(members.Except(present.Where(x => x.Audience == SurveyAudience.Member).Select(x => x.MemberId!.Value))
            .Select(id => SurveyInvitation.ForMember(survey, id)));

        await _invitations.InsertManyAsync(added, autoSave: true);
    }

    public async Task RemoveInvitationAsync(Guid surveyId, Guid invitationId)
    {
        await GetToInviteAsync(surveyId);
        await _invitations.DeleteAsync(await _invitations.GetAsync(
            x => x.Id == invitationId && x.SurveyId == surveyId && x.Audience != SurveyAudience.Link));
    }

    /// <summary>
    /// Not tracked: otherwise a change of its invitations gives the survey a new concurrency stamp, and whoever is
    /// editing the questions could not save them.
    /// </summary>
    private async Task<Survey> GetToInviteAsync(Guid surveyId)
    {
        using (_surveys.DisableTracking())
        {
            var survey = await _surveys.GetAsync(surveyId, includeDetails: false);
            survey.RequireNotClosed();
            return survey;
        }
    }

    /// <summary>An active member of the survey's company opened its link.</summary>
    /// <returns>The company to work in.</returns>
    public async Task<Guid> JoinByLinkAsync(string code, Guid userId)
    {
        var survey = await _surveys.FindByInviteCodeAsync(code);
        // A stranger learns nothing about the survey, not even that the link is real.
        if (survey is null || await _members.FindActiveAsync(survey.TenantId!.Value, userId) is not { } member)
        {
            throw new BusinessException(ErrorCodes.SurveyLinkInvalid);
        }

        if (!survey.IsOpen(Clock.Now))
        {
            throw new BusinessException(ErrorCodes.SurveyNotOpen);
        }

        using (CurrentTenant.Change(survey.TenantId))
        {
            if (!await _surveys.IsInvitedAsync(survey.Id, member.Id))
            {
                await _invitations.InsertAsync(SurveyInvitation.ByLink(survey, member.Id), autoSave: true);
            }
        }

        return survey.TenantId!.Value;
    }
}

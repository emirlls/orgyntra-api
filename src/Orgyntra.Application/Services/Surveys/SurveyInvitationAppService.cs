using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Orgyntra.DomainServices.Audit;
using Orgyntra.DomainServices.Responses;
using Orgyntra.DomainServices.Surveys;
using Orgyntra.Dtos.Surveys;
using Orgyntra.Entities.SurveyInvitations;
using Orgyntra.Entities.Teams;
using Orgyntra.Enums.Audit;
using Orgyntra.Enums.Surveys;
using Orgyntra.Permissions;
using Orgyntra.Repositories.CompanyMembers;
using Orgyntra.Repositories.Surveys;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Services.Surveys;

[Authorize(OrgyntraPermissions.Company.ManageSurveys)]
public class SurveyInvitationAppService : OrgyntraAppService, ISurveyInvitationAppService
{
    private readonly ISurveyRepository _surveys;
    private readonly IRepository<SurveyInvitation, Guid> _invitations;
    private readonly IRepository<Team, Guid> _teams;
    private readonly ICompanyMemberRepository _members;
    private readonly SurveyInvitationDesk _desk;
    private readonly ResponseDesk _responses;
    private readonly AuditTrail _audit;

    public SurveyInvitationAppService(
        ISurveyRepository surveys,
        IRepository<SurveyInvitation, Guid> invitations,
        IRepository<Team, Guid> teams,
        ICompanyMemberRepository members,
        SurveyInvitationDesk desk,
        ResponseDesk responses, AuditTrail audit)
    {
        _surveys = surveys;
        _invitations = invitations;
        _teams = teams;
        _members = members;
        _desk = desk;
        _responses = responses;
        _audit = audit;
    }

    public async Task<SurveyInviteesDto> GetAsync(Guid id)
    {
        var survey = await _surveys.GetAsync(id, includeDetails: false);
        var invitations = await _invitations.GetListAsync(x => x.SurveyId == id);
        var teamIds = invitations.Where(x => x.TeamId != null).Select(x => x.TeamId!.Value).ToList();
        var teams = await _teams.GetListAsync(x => teamIds.Contains(x.Id));
        var byMember = invitations.Where(x => x.Audience == SurveyAudience.Member).ToDictionary(x => x.MemberId!.Value, x => x.Id);
        var (_, members) = await _members.GetProfilesAsync(
            CurrentTenant.GetId(), new MemberFilter(null, null, null, byMember.Keys), 0, byMember.Count);

        return new SurveyInviteesDto
        {
            EveryoneId = invitations.FirstOrDefault(x => x.Audience == SurveyAudience.Everyone)?.Id,
            Teams = teams.OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(t => new InvitedTeamDto { Id = invitations.First(x => x.TeamId == t.Id).Id, TeamId = t.Id, Name = t.Name }).ToList(),
            Members = members.Select(m => new InvitedMemberDto
            {
                Id = byMember[m.Id], MemberId = m.Id, Name = m.Name, Surname = m.Surname, Email = m.Email
            }).ToList(),
            LinkCount = invitations.Count(x => x.Audience == SurveyAudience.Link),
            InviteCode = survey.InviteCode,
            ResponseCount = survey.ResponseCount ?? await _responses.CountAsync(id),
            InvitedCount = survey.InvitedCount ?? await _surveys.CountInvitedAsync(id)
        };
    }

    public Task InviteAsync(Guid id, SurveyInviteInput input) => _desk.InviteAsync(id, input.Everyone, input.TeamIds, input.MemberIds);

    public Task RemoveAsync(Guid id, Guid invitationId) => _desk.RemoveInvitationAsync(id, invitationId);

    public async Task RenewLinkAsync(Guid id)
    {
        var survey = await _surveys.GetAsync(id);
        survey.RenewInviteCode();
        await _surveys.UpdateAsync(survey);
        await _audit.RecordAsync(AuditAction.SurveyLinkRenewed, survey.Title);
    }

    public async Task RemoveLinkAsync(Guid id)
    {
        var survey = await _surveys.GetAsync(id);
        survey.RemoveInviteCode();
        await _surveys.UpdateAsync(survey);
        await _audit.RecordAsync(AuditAction.SurveyLinkRemoved, survey.Title);
    }
}

using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Orgyntra.Companies;
using Orgyntra.Permissions;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Surveys;

[Authorize(OrgyntraPermissions.Company.ManageSurveys)]
public class SurveyAppService : OrgyntraAppService, ISurveyAppService
{
    private readonly ISurveyRepository _surveys;
    private readonly IRepository<SurveyInvitation, Guid> _invitations;
    private readonly IRepository<Team, Guid> _teams;
    private readonly ICompanyMemberRepository _members;
    private readonly SurveyDesk _desk;

    public SurveyAppService(
        ISurveyRepository surveys,
        IRepository<SurveyInvitation, Guid> invitations,
        IRepository<Team, Guid> teams,
        ICompanyMemberRepository members,
        SurveyDesk desk)
    {
        _surveys = surveys;
        _invitations = invitations;
        _teams = teams;
        _members = members;
        _desk = desk;
    }

    public async Task<PagedResultDto<SurveyListItemDto>> GetListAsync(PagedResultRequestDto input)
    {
        var query = await _surveys.GetQueryableAsync();
        return new PagedResultDto<SurveyListItemDto>(
            await _surveys.GetCountAsync(),
            await AsyncExecuter.ToListAsync(query
                .OrderByDescending(s => s.CreatedAt).Skip(input.SkipCount).Take(input.MaxResultCount)
                .Select(s => new SurveyListItemDto { Id = s.Id, Title = s.Title, Status = s.Status, EndsAt = s.EndsAt })));
    }

    public async Task<SurveyDto> GetAsync(Guid id) => ToDto(await _surveys.GetAsync(id));

    public async Task<SurveyDto> CreateAsync(SurveyCreateInput input)
    {
        var survey = new Survey(GuidGenerator.Create(), CurrentTenant.GetId(), input.Title, Clock.Now);
        if (input.UseTemplate)
        {
            var turkish = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr";
            survey.SetQuestions(CompanyPulseTemplate.Questions(turkish), GuidGenerator.Create);
        }

        return ToDto(await _surveys.InsertAsync(survey, autoSave: true));
    }

    public async Task<SurveyDto> UpdateAsync(Guid id, SurveyUpdateInput input)
    {
        var survey = await _surveys.GetAsync(id);
        survey.ConcurrencyStamp = input.ConcurrencyStamp;
        survey.Describe(input.Title, input.Description, input.EndsAt);
        survey.SetQuestions(
            input.Questions.Select(q => new NewQuestion(q.Kind, q.Topic, q.Text, q.IsRequired, q.Options)), GuidGenerator.Create);
        return ToDto(await _surveys.UpdateAsync(survey, autoSave: true));
    }

    public async Task DeleteAsync(Guid id)
    {
        var survey = await _surveys.GetAsync(id);
        survey.Require(SurveyStatus.Draft);
        await _surveys.DeleteAsync(survey);
    }

    public Task PublishAsync(Guid id) => _desk.PublishAsync(id);

    public async Task MoveEndAsync(Guid id, SurveyEndInput input)
    {
        var survey = await _surveys.GetAsync(id);
        survey.MoveEnd(input.EndsAt, Clock.Now);
        await _surveys.UpdateAsync(survey);
    }

    public Task CloseAsync(Guid id) => _desk.CloseAsync(id);

    public async Task<SurveyInviteesDto> GetInviteesAsync(Guid id)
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
            InvitedCount = survey.InvitedCount ?? await _surveys.CountInvitedAsync(id)
        };
    }

    public Task InviteAsync(Guid id, SurveyInviteInput input) => _desk.InviteAsync(id, input.Everyone, input.TeamIds, input.MemberIds);

    public Task RemoveInvitationAsync(Guid id, Guid invitationId) => _desk.RemoveInvitationAsync(id, invitationId);

    public async Task RenewLinkAsync(Guid id)
    {
        var survey = await _surveys.GetAsync(id);
        survey.RenewInviteCode();
        await _surveys.UpdateAsync(survey);
    }

    public async Task RemoveLinkAsync(Guid id)
    {
        var survey = await _surveys.GetAsync(id);
        survey.RemoveInviteCode();
        await _surveys.UpdateAsync(survey);
    }

    private static SurveyDto ToDto(Survey survey) => new()
    {
        Id = survey.Id,
        Title = survey.Title,
        Description = survey.Description,
        Status = survey.Status,
        EndsAt = survey.EndsAt,
        ConcurrencyStamp = survey.ConcurrencyStamp,
        Questions = survey.Questions.OrderBy(q => q.Order).Select(q => new QuestionDto
        {
            Id = q.Id,
            Kind = q.Kind,
            Topic = q.Topic,
            Text = q.Text,
            IsRequired = q.IsRequired,
            Options = q.Options.OrderBy(o => o.Order).Select(o => new OptionDto { Id = o.Id, Text = o.Text }).ToList()
        }).ToList()
    };
}

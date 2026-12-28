using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Orgyntra.Constants;
using Orgyntra.DomainServices.Participation;
using Orgyntra.DomainServices.Responses;
using Orgyntra.DomainServices.Surveys;
using Orgyntra.Dtos.Surveys;
using Orgyntra.Entities.PendingResponses;
using Orgyntra.Entities.Surveys;
using Orgyntra.Permissions;
using Orgyntra.Repositories.CompanyMembers;
using Orgyntra.Repositories.Surveys;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;

namespace Orgyntra.Services.Surveys;

public class MySurveyAppService : OrgyntraAppService, IMySurveyAppService
{
    private readonly ISurveyRepository _surveys;
    private readonly ICompanyMemberRepository _members;
    private readonly SurveyInvitationDesk _invitations;
    private readonly ParticipationDesk _participation;
    private readonly ResponseDesk _responses;

    public MySurveyAppService(
        ISurveyRepository surveys,
        ICompanyMemberRepository members,
        SurveyInvitationDesk invitations,
        ParticipationDesk participation,
        ResponseDesk responses)
    {
        _surveys = surveys;
        _members = members;
        _invitations = invitations;
        _participation = participation;
        _responses = responses;
    }

    [Authorize(OrgyntraPermissions.Company.Default)]
    public async Task<ListResultDto<MySurveyDto>> GetListAsync()
    {
        var userId = CurrentUser.GetId();
        var member = await _members.FindActiveAsync(CurrentTenant.GetId(), userId) ?? throw new AbpAuthorizationException();
        var items = new List<MySurveyDto>();
        foreach (var survey in await _surveys.GetOpenForAsync(member.Id, Clock.Now))
        {
            var pseudonym = await _participation.GetPseudonymAsync(survey.Id, userId);
            items.Add(Fill(new MySurveyDto(), survey, await _responses.FindAsync(survey.Id, pseudonym)));
        }

        return new ListResultDto<MySurveyDto>(items);
    }

    [Authorize(OrgyntraPermissions.Company.Default)]
    public async Task<MySurveyDetailsDto> GetAsync(Guid id)
    {
        var survey = await GetOpenAsync(id);
        var participant = await _participation.AdmitAsync(id, CurrentUser.GetId());
        var response = await _responses.FindAsync(id, participant.Pseudonym);
        var details = Fill(new MySurveyDetailsDto(), survey, response);
        details.Questions = QuestionDtos.From(survey);
        details.Answers = response?.GetAnswers()
            .Select(a => new AnswerDto { QuestionId = a.QuestionId, Number = a.Number, OptionIds = a.OptionIds.ToList(), Text = a.Text }).ToList() ?? [];
        return details;
    }

    [Authorize(OrgyntraPermissions.Company.Default)]
    public async Task AnswerAsync(Guid id, AnswersInput input)
    {
        // Closing waits for this answer, or this waits for the closing and is refused; none is lost in between.
        await _surveys.LockAsync(id, exclusive: false);
        var survey = await GetOpenAsync(id);
        var participant = await _participation.AdmitAsync(id, CurrentUser.GetId());
        await _responses.AnswerAsync(survey, participant.Pseudonym, participant.DepartmentId,
            input.Answers.Select(a => new GivenAnswer(a.QuestionId, a.Number, a.OptionIds, a.Text)).ToList());
    }

    [Authorize]
    public async Task<SurveyJoinedDto> JoinAsync(SurveyJoinInput input)
        => new() { CompanyId = await _invitations.JoinByLinkAsync(input.Code, CurrentUser.GetId()) };

    /// <summary>
    /// Not tracked: otherwise each new response gives the survey a new concurrency stamp, and people who answer at the
    /// same time get in each other's way.
    /// </summary>
    private async Task<Survey> GetOpenAsync(Guid id)
    {
        using (_surveys.DisableTracking())
        {
            var survey = await _surveys.GetAsync(id);
            return survey.IsOpen(Clock.Now) ? survey : throw new BusinessException(ErrorCodes.SurveyNotOpen);
        }
    }

    private static T Fill<T>(T dto, Survey survey, PendingResponse? response) where T : MySurveyDto
    {
        dto.Id = survey.Id;
        dto.Title = survey.Title;
        dto.Description = survey.Description;
        dto.EndsAt = survey.EndsAt!.Value;
        dto.HasAnswered = response is not null;
        return dto;
    }
}

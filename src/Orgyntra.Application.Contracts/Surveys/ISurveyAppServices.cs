using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Orgyntra.Surveys;

public interface ISurveyAppService : IApplicationService
{
    /// <summary>Newest first.</summary>
    Task<PagedResultDto<SurveyListItemDto>> GetListAsync(PagedResultRequestDto input);

    Task<SurveyDto> GetAsync(Guid id);

    Task<SurveyDto> CreateAsync(SurveyCreateInput input);

    /// <summary>Replaces the whole draft, its questions included.</summary>
    Task<SurveyDto> UpdateAsync(Guid id, SurveyUpdateInput input);

    /// <summary>Only a draft.</summary>
    Task DeleteAsync(Guid id);

    Task PublishAsync(Guid id);

    Task MoveEndAsync(Guid id, SurveyEndInput input);

    Task CloseAsync(Guid id);

    Task<SurveyInviteesDto> GetInviteesAsync(Guid id);

    Task InviteAsync(Guid id, SurveyInviteInput input);

    Task RemoveInvitationAsync(Guid id, Guid invitationId);

    /// <summary>Makes the invite link, or a new one in its place.</summary>
    Task RenewLinkAsync(Guid id);

    Task RemoveLinkAsync(Guid id);
}

/// <summary>Surveys as a member who was invited sees them.</summary>
public interface IMySurveyAppService : IApplicationService
{
    Task<ListResultDto<MySurveyDto>> GetListAsync();

    Task<MySurveyDetailsDto> GetAsync(Guid id);

    /// <summary>Answers, or replaces one's own answers while the survey is open.</summary>
    Task AnswerAsync(Guid id, AnswersInput input);

    /// <summary>By the invite link, whatever company is current.</summary>
    Task<SurveyJoinedDto> JoinAsync(SurveyJoinInput input);
}

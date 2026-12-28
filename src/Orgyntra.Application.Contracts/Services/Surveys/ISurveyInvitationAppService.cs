using System;
using System.Threading.Tasks;
using Orgyntra.Dtos.Surveys;
using Volo.Abp.Application.Services;

namespace Orgyntra.Services.Surveys;

/// <summary>Who may take part in a survey: everyone, teams, members, or whoever has the link.</summary>
public interface ISurveyInvitationAppService : IApplicationService
{
    Task<SurveyInviteesDto> GetAsync(Guid id);

    Task InviteAsync(Guid id, SurveyInviteInput input);

    Task RemoveAsync(Guid id, Guid invitationId);

    /// <summary>Makes the invite link, or a new one in its place.</summary>
    Task RenewLinkAsync(Guid id);

    Task RemoveLinkAsync(Guid id);
}

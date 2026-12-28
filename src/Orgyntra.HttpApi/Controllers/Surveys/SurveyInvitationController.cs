using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Dtos.Surveys;
using Orgyntra.Services.Surveys;

namespace Orgyntra.Controllers.Surveys;

[Authorize]
[Route(Api + "/surveys/{id:guid}")]
public class SurveyInvitationController(ISurveyInvitationAppService invitations) : OrgyntraController, ISurveyInvitationAppService
{
    [HttpGet("invitees")]
    public Task<SurveyInviteesDto> GetAsync(Guid id) => invitations.GetAsync(id);

    [HttpPost("invitees")]
    public Task InviteAsync(Guid id, SurveyInviteInput input) => invitations.InviteAsync(id, input);

    [HttpDelete("invitees/{invitationId:guid}")]
    public Task RemoveAsync(Guid id, Guid invitationId) => invitations.RemoveAsync(id, invitationId);

    [HttpPost("link")]
    public Task RenewLinkAsync(Guid id) => invitations.RenewLinkAsync(id);

    [HttpDelete("link")]
    public Task RemoveLinkAsync(Guid id) => invitations.RemoveLinkAsync(id);
}

using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Dtos.Invitations;
using Orgyntra.Services.Invitations;
using Volo.Abp.Application.Dtos;

namespace Orgyntra.Controllers.Invitations;

[Authorize]
[Route(Api + "/invitations")]
public class InvitationController(IInvitationAppService invitations) : OrgyntraController, IInvitationAppService
{
    [HttpGet]
    public Task<ListResultDto<InvitationDto>> GetListAsync() => invitations.GetListAsync();

    [HttpPost]
    public Task CreateAsync(InvitationInput input) => invitations.CreateAsync(input);

    [HttpPost("{id:guid}/resend")]
    public Task ResendAsync(Guid id) => invitations.ResendAsync(id);

    [HttpDelete("{id:guid}")]
    public Task CancelAsync(Guid id) => invitations.CancelAsync(id);
}

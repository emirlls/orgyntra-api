using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Dtos.Accounts;
using Orgyntra.Dtos.Invitations;
using Orgyntra.Services.Invitations;

namespace Orgyntra.Controllers.Invitations;

/// <summary>Opened with an invitation link; the first two need no account.</summary>
[Route(Api + "/invitation-acceptance")]
public class InvitationAcceptanceController(IInvitationAcceptanceAppService acceptance)
    : OrgyntraController, IInvitationAcceptanceAppService
{
    [AllowAnonymous]
    [HttpPost("preview")]
    public Task<InvitationPreviewDto> PreviewAsync(EmailTokenInput input) => acceptance.PreviewAsync(input);

    [AllowAnonymous]
    [HttpPost("sign-up")]
    public Task<InvitationAcceptedDto> SignUpAsync(InvitationSignUpInput input) => acceptance.SignUpAsync(input);

    [Authorize]
    [HttpPost]
    public Task<InvitationAcceptedDto> AcceptAsync(EmailTokenInput input) => acceptance.AcceptAsync(input);
}

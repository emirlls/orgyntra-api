using System.Threading.Tasks;
using Orgyntra.Dtos.Accounts;
using Orgyntra.Dtos.Invitations;
using Volo.Abp.Application.Services;

namespace Orgyntra.Services.Invitations;

/// <summary>The side of the person who was invited.</summary>
public interface IInvitationAcceptanceAppService : IApplicationService
{
    Task<InvitationPreviewDto> PreviewAsync(EmailTokenInput input);

    /// <summary>For someone without an account.</summary>
    Task<InvitationAcceptedDto> SignUpAsync(InvitationSignUpInput input);

    /// <summary>For the signed-in account.</summary>
    Task<InvitationAcceptedDto> AcceptAsync(EmailTokenInput input);
}

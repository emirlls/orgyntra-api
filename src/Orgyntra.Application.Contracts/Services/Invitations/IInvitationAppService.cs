using System;
using System.Threading.Tasks;
using Orgyntra.Dtos.Invitations;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Orgyntra.Services.Invitations;

public interface IInvitationAppService : IApplicationService
{
    Task<ListResultDto<InvitationDto>> GetListAsync();

    /// <summary>Sends the link to the address; the inviting administrator never sees it.</summary>
    Task CreateAsync(InvitationInput input);

    /// <summary>Sends a new link; the old one stops working.</summary>
    Task ResendAsync(Guid id);

    Task CancelAsync(Guid id);
}

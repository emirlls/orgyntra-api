using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Orgyntra.Permissions;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;

namespace Orgyntra.Companies;

[Authorize(OrgyntraPermissions.Company.ManagePeople)]
public class InvitationAppService : OrgyntraAppService, IInvitationAppService
{
    private readonly IRepository<CompanyInvitation, Guid> _invitations;
    private readonly CompanyDoor _door;

    public InvitationAppService(IRepository<CompanyInvitation, Guid> invitations, CompanyDoor door)
    {
        _invitations = invitations;
        _door = door;
    }

    public async Task<ListResultDto<InvitationDto>> GetListAsync()
        => new((await _invitations.GetListAsync()).OrderBy(x => x.Email, StringComparer.Ordinal).Select(x => new InvitationDto
        {
            Id = x.Id,
            Email = x.Email,
            Role = x.Role,
            DepartmentId = x.DepartmentId,
            TeamId = x.TeamId,
            ExpiresAt = x.ExpiresAt,
            IsExpired = x.IsExpired(Clock.Now)
        }).ToList());

    public async Task<InvitationLinkDto> CreateAsync(InvitationInput input)
    {
        var (invitation, token) = await _door.InviteAsync(input.Email, input.Role, input.DepartmentId, input.TeamId);
        return new InvitationLinkDto { Id = invitation.Id, Token = token, ExpiresAt = invitation.ExpiresAt };
    }

    public async Task<InvitationLinkDto> RenewAsync(Guid id)
    {
        var invitation = await _invitations.GetAsync(id);
        var token = invitation.IssueToken(Clock.Now);
        await _invitations.UpdateAsync(invitation);
        return new InvitationLinkDto { Id = id, Token = token, ExpiresAt = invitation.ExpiresAt };
    }

    public async Task CancelAsync(Guid id) => await _invitations.DeleteAsync(await _invitations.GetAsync(id));
}

using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Orgyntra.DomainServices.Companies;
using Orgyntra.Dtos.Invitations;
using Orgyntra.Entities.CompanyInvitations;
using Orgyntra.Mailing;
using Orgyntra.Permissions;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.TenantManagement;

namespace Orgyntra.Services.Invitations;

[Authorize(OrgyntraPermissions.Company.ManagePeople)]
public class InvitationAppService : OrgyntraAppService, IInvitationAppService
{
    private readonly IRepository<CompanyInvitation, Guid> _invitations;
    private readonly ITenantRepository _companies;
    private readonly CompanyDoor _door;
    private readonly Letters _letters;

    public InvitationAppService(
        IRepository<CompanyInvitation, Guid> invitations, ITenantRepository companies, CompanyDoor door, Letters letters)
    {
        _invitations = invitations;
        _companies = companies;
        _door = door;
        _letters = letters;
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

    public async Task CreateAsync(InvitationInput input)
    {
        var (invitation, token) = await _door.InviteAsync(input.Email, input.Role, input.DepartmentId, input.TeamId);
        await SendAsync(invitation, token);
    }

    public async Task ResendAsync(Guid id)
    {
        var invitation = await _invitations.GetAsync(id);
        var token = invitation.IssueToken(Clock.Now);
        await _invitations.UpdateAsync(invitation, autoSave: true);
        await SendAsync(invitation, token);
    }

    public async Task CancelAsync(Guid id) => await _invitations.DeleteAsync(await _invitations.GetAsync(id));

    /// <summary>When the mail is not taken, the error undoes the invitation as well.</summary>
    private async Task SendAsync(CompanyInvitation invitation, string token)
    {
        using (CurrentTenant.Change(null))
        {
            var company = await _companies.GetAsync(invitation.TenantId!.Value, includeDetails: false);
            await _letters.SendCompanyInvitationAsync(invitation.Email, company.Name, token);
        }
    }
}

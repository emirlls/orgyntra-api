using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Orgyntra.Constants;
using Orgyntra.DomainServices.Accounts;
using Orgyntra.DomainServices.Companies;
using Orgyntra.Dtos.Accounts;
using Orgyntra.Dtos.Invitations;
using Volo.Abp;
using Volo.Abp.Identity;
using Volo.Abp.TenantManagement;
using Volo.Abp.Users;

namespace Orgyntra.Services.Invitations;

public class InvitationAcceptanceAppService : OrgyntraAppService, IInvitationAcceptanceAppService
{
    private readonly CompanyDoor _door;
    private readonly AccountDirectory _accounts;
    private readonly ITenantRepository _companies;
    private readonly IIdentityUserRepository _users;

    public InvitationAcceptanceAppService(
        CompanyDoor door, AccountDirectory accounts, ITenantRepository companies, IIdentityUserRepository users)
    {
        _door = door;
        _accounts = accounts;
        _companies = companies;
        _users = users;
    }

    [AllowAnonymous]
    public async Task<InvitationPreviewDto> PreviewAsync(EmailTokenInput input)
    {
        var invitation = await _door.GetByTokenAsync(input.Token);
        using (CurrentTenant.Change(null))
        {
            var company = await _companies.FindAsync(invitation.TenantId!.Value, includeDetails: false)
                          ?? throw new BusinessException(ErrorCodes.InvitationInvalid);
            return new InvitationPreviewDto
            {
                CompanyName = company.Name,
                Email = invitation.Email,
                HasAccount = await _users.FindByNormalizedEmailAsync(invitation.NormalizedEmail, includeDetails: false) is not null
            };
        }
    }

    /// <summary>Open even while new companies cannot sign up: the invitation is the permission.</summary>
    [AllowAnonymous]
    public async Task<InvitationAcceptedDto> SignUpAsync(InvitationSignUpInput input)
    {
        var invitation = await _door.GetByTokenAsync(input.Token);
        var account = await _accounts.CreateAsync(new NewAccount(invitation.Email, input.Password, input.Name, input.Surname));
        await _door.AcceptAsync(invitation, account);
        return new InvitationAcceptedDto { CompanyId = invitation.TenantId!.Value };
    }

    [Authorize]
    public async Task<InvitationAcceptedDto> AcceptAsync(EmailTokenInput input)
    {
        var invitation = await _door.GetByTokenAsync(input.Token);
        using (CurrentTenant.Change(null))
        {
            await _door.AcceptAsync(invitation, await _users.GetAsync(CurrentUser.GetId(), includeDetails: false));
        }

        return new InvitationAcceptedDto { CompanyId = invitation.TenantId!.Value };
    }
}

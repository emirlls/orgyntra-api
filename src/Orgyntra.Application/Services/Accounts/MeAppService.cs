using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Orgyntra.Dtos.Accounts;
using Orgyntra.Entities.CompanySuspensions;
using Orgyntra.Permissions;
using Orgyntra.Repositories.CompanyMembers;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Security.Claims;
using Volo.Abp.TenantManagement;
using Volo.Abp.Users;

namespace Orgyntra.Services.Accounts;

/// <summary>Any signed-in account; answers the same whatever company is current.</summary>
[Authorize]
public class MeAppService : OrgyntraAppService, IMeAppService
{
    private readonly IIdentityUserRepository _users;
    private readonly ICompanyMemberRepository _members;
    private readonly ITenantRepository _companies;
    private readonly IRepository<CompanySuspension, Guid> _suspensions;
    private readonly ICurrentPrincipalAccessor _principal;

    public MeAppService(
        IIdentityUserRepository users,
        ICompanyMemberRepository members,
        ITenantRepository companies,
        IRepository<CompanySuspension, Guid> suspensions,
        ICurrentPrincipalAccessor principal)
    {
        _users = users;
        _members = members;
        _companies = companies;
        _suspensions = suspensions;
        _principal = principal;
    }

    public async Task<MeDto> GetAsync()
    {
        using (CurrentTenant.Change(null))
        {
            var user = await _users.GetAsync(CurrentUser.GetId(), includeDetails: false);
            var me = new MeDto
            {
                Id = user.Id,
                Email = user.Email,
                Name = user.Name,
                Surname = user.Surname,
                IsPlatformAdmin = PlatformAdmin.Is(_principal.Principal)
            };

            foreach (var member in await _members.GetActiveOfUserAsync(user.Id))
            {
                // A deleted company is gone for its members too.
                if (await _companies.FindAsync(member.TenantId!.Value, includeDetails: false) is { } company)
                {
                    me.Companies.Add(new MyCompanyDto
                    {
                        Id = company.Id,
                        Name = company.Name,
                        Role = member.Role,
                        IsSuspended = await _suspensions.FindAsync(company.Id) is not null
                    });
                }
            }

            me.Companies = me.Companies.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            return me;
        }
    }
}

using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Orgyntra.DomainServices.Companies;
using Orgyntra.Dtos.Companies;
using Orgyntra.Permissions;
using Orgyntra.Repositories.CompanyMembers;
using Volo.Abp.Authorization;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Volo.Abp.Users;

namespace Orgyntra.Services.Companies;

[Authorize(OrgyntraPermissions.Company.Default)]
public class CompanyAppService : OrgyntraAppService, ICompanyAppService
{
    private readonly ITenantRepository _companies;
    private readonly ICompanyMemberRepository _members;
    private readonly CompanyOpener _opener;

    public CompanyAppService(ITenantRepository companies, ICompanyMemberRepository members, CompanyOpener opener)
    {
        _companies = companies;
        _members = members;
        _opener = opener;
    }

    public async Task<CompanyDto> GetAsync()
        => await ToDtoAsync(await _companies.GetAsync(CurrentTenant.GetId(), includeDetails: false));

    [Authorize(OrgyntraPermissions.Company.Manage)]
    public async Task<CompanyDto> RenameAsync(CompanyRenameInput input)
        => await ToDtoAsync(await _opener.RenameAsync(CurrentTenant.GetId(), input.Name));

    private async Task<CompanyDto> ToDtoAsync(Tenant company)
    {
        // The permission check passed a moment ago; the membership can only be gone if it was removed just now.
        var member = await _members.FindActiveAsync(company.Id, CurrentUser.GetId()) ?? throw new AbpAuthorizationException();
        return new CompanyDto
        {
            Id = company.Id,
            Name = company.Name,
            Role = member.Role,
            Permissions = CompanyRolePermissions.Of(member.Role)
        };
    }
}

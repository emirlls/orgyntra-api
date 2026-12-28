using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Orgyntra.Dtos.Platform;
using Orgyntra.Permissions;
using Orgyntra.Repositories.CompanyMembers;
using Volo.Abp.Application.Dtos;
using Volo.Abp.TenantManagement;

namespace Orgyntra.Services.Platform;

[Authorize(OrgyntraPermissions.Platform.Companies)]
public class PlatformCompanyAppService : OrgyntraAppService, IPlatformCompanyAppService
{
    private readonly ITenantRepository _companies;
    private readonly ICompanyMemberRepository _members;

    public PlatformCompanyAppService(ITenantRepository companies, ICompanyMemberRepository members)
    {
        _companies = companies;
        _members = members;
    }

    public async Task<PagedResultDto<PlatformCompanyDto>> GetListAsync(PlatformCompanyListInput input)
    {
        var total = await _companies.GetCountAsync(input.Filter);
        var companies = await _companies.GetListAsync(nameof(Tenant.Name), input.MaxResultCount, input.SkipCount, input.Filter);
        var memberCounts = await _members.CountActiveAsync(companies.Select(c => c.Id).ToList());

        return new PagedResultDto<PlatformCompanyDto>(total, companies.Select(c => new PlatformCompanyDto
        {
            Id = c.Id,
            Name = c.Name,
            CreationTime = c.CreationTime,
            MemberCount = memberCounts.GetValueOrDefault(c.Id)
        }).ToList());
    }
}

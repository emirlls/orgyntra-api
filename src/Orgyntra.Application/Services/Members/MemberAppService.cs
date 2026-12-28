using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Orgyntra.DomainServices.Companies;
using Orgyntra.Dtos.Members;
using Orgyntra.Entities.Teams;
using Orgyntra.Permissions;
using Orgyntra.Repositories.CompanyMembers;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Services.Members;

[Authorize(OrgyntraPermissions.Company.ViewPeople)]
public class MemberAppService : OrgyntraAppService, IMemberAppService
{
    private readonly ICompanyMemberRepository _members;
    private readonly IRepository<TeamMember> _teamMembers;
    private readonly CompanyDoor _door;

    public MemberAppService(ICompanyMemberRepository members, IRepository<TeamMember> teamMembers, CompanyDoor door)
    {
        _members = members;
        _teamMembers = teamMembers;
        _door = door;
    }

    public async Task<PagedResultDto<MemberDto>> GetListAsync(MemberListInput input)
    {
        var (total, page) = await _members.GetProfilesAsync(
            CurrentTenant.GetId(), new MemberFilter(input.Filter, input.DepartmentId, input.TeamId), input.SkipCount, input.MaxResultCount);
        var ids = page.Select(m => m.Id).ToList();
        var teams = (await _teamMembers.GetListAsync(x => ids.Contains(x.MemberId))).ToLookup(x => x.MemberId, x => x.TeamId);

        return new PagedResultDto<MemberDto>(total, page.Select(m => new MemberDto
        {
            Id = m.Id,
            Name = m.Name,
            Surname = m.Surname,
            Email = m.Email,
            Role = m.Role,
            DepartmentId = m.DepartmentId,
            TeamIds = teams[m.Id].ToList()
        }).ToList());
    }

    [Authorize(OrgyntraPermissions.Company.ManagePeople)]
    public async Task UpdateAsync(Guid id, MemberUpdateInput input) => await _door.ChangeAsync(id, input.Role, input.DepartmentId);

    [Authorize(OrgyntraPermissions.Company.ManagePeople)]
    public async Task RemoveAsync(Guid id) => await _door.RemoveAsync(id);
}

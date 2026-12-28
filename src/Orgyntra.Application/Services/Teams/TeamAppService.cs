using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Orgyntra.Constants;
using Orgyntra.Dtos.Companies;
using Orgyntra.Dtos.Teams;
using Orgyntra.Entities.CompanyMembers;
using Orgyntra.Entities.CompanyUnits;
using Orgyntra.Entities.Teams;
using Orgyntra.Permissions;
using Orgyntra.Repositories.CompanyMembers;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Services.Teams;

[Authorize(OrgyntraPermissions.Company.ViewPeople)]
public class TeamAppService : OrgyntraAppService, ITeamAppService
{
    private readonly IRepository<Team, Guid> _teams;
    private readonly IRepository<TeamMember> _teamMembers;
    private readonly ICompanyMemberRepository _members;

    public TeamAppService(IRepository<Team, Guid> teams, IRepository<TeamMember> teamMembers, ICompanyMemberRepository members)
    {
        _teams = teams;
        _teamMembers = teamMembers;
        _members = members;
    }

    public async Task<ListResultDto<CompanyUnitDto>> GetListAsync()
    {
        var teamMembers = await _teamMembers.GetQueryableAsync();
        var teams = await _teams.GetQueryableAsync();
        return new ListResultDto<CompanyUnitDto>(await AsyncExecuter.ToListAsync(teams
            .OrderBy(t => t.Name)
            .Select(t => new CompanyUnitDto { Id = t.Id, Name = t.Name, MemberCount = teamMembers.Count(m => m.TeamId == t.Id) })));
    }

    [Authorize(OrgyntraPermissions.Company.ManagePeople)]
    public async Task<CompanyUnitDto> CreateAsync(CompanyUnitInput input)
    {
        await EnsureNameIsFreeAsync(input.Name, null);
        var team = await _teams.InsertAsync(new Team(GuidGenerator.Create(), CurrentTenant.GetId(), input.Name));
        return new CompanyUnitDto { Id = team.Id, Name = team.Name };
    }

    [Authorize(OrgyntraPermissions.Company.ManagePeople)]
    public async Task RenameAsync(Guid id, CompanyUnitInput input)
    {
        var team = await _teams.GetAsync(id);
        await EnsureNameIsFreeAsync(input.Name, id);
        team.Rename(input.Name);
        await _teams.UpdateAsync(team);
    }

    [Authorize(OrgyntraPermissions.Company.ManagePeople)]
    public async Task DeleteAsync(Guid id) => await _teams.DeleteAsync(await _teams.GetAsync(id));

    [Authorize(OrgyntraPermissions.Company.ManagePeople)]
    public async Task AddMembersAsync(Guid id, TeamMembersInput input)
    {
        var team = await _teams.GetAsync(id);
        var wanted = input.MemberIds.Distinct().ToList();
        // Through the company filter, so another company's member counts as missing.
        if (await _members.CountAsync(m => wanted.Contains(m.Id) && m.IsActive) != wanted.Count)
        {
            throw new EntityNotFoundException(typeof(CompanyMember));
        }

        var present = (await _teamMembers.GetListAsync(x => x.TeamId == id)).Select(x => x.MemberId);
        await _teamMembers.InsertManyAsync(wanted.Except(present).Select(memberId => new TeamMember(team.TenantId!.Value, id, memberId)));
    }

    [Authorize(OrgyntraPermissions.Company.ManagePeople)]
    public async Task RemoveMemberAsync(Guid id, Guid memberId)
        => await _teamMembers.DeleteAsync(x => x.TeamId == id && x.MemberId == memberId);

    private async Task EnsureNameIsFreeAsync(string name, Guid? ownId)
    {
        var normalized = CompanyUnit.Normalize(name);
        if (await _teams.AnyAsync(x => x.NormalizedName == normalized && x.Id != ownId))
        {
            throw new BusinessException(ErrorCodes.UnitNameTaken);
        }
    }
}

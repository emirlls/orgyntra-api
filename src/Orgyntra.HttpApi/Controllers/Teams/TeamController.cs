using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Dtos.Companies;
using Orgyntra.Dtos.Teams;
using Orgyntra.Services.Teams;
using Volo.Abp.Application.Dtos;

namespace Orgyntra.Controllers.Teams;

[Authorize]
[Route(Api + "/teams")]
public class TeamController(ITeamAppService teams) : OrgyntraController, ITeamAppService
{
    [HttpGet]
    public Task<ListResultDto<CompanyUnitDto>> GetListAsync() => teams.GetListAsync();

    [HttpPost]
    public Task<CompanyUnitDto> CreateAsync(CompanyUnitInput input) => teams.CreateAsync(input);

    [HttpPut("{id:guid}")]
    public Task RenameAsync(Guid id, CompanyUnitInput input) => teams.RenameAsync(id, input);

    [HttpDelete("{id:guid}")]
    public Task DeleteAsync(Guid id) => teams.DeleteAsync(id);

    [HttpPost("{id:guid}/members")]
    public Task AddMembersAsync(Guid id, TeamMembersInput input) => teams.AddMembersAsync(id, input);

    [HttpDelete("{id:guid}/members/{memberId:guid}")]
    public Task RemoveMemberAsync(Guid id, Guid memberId) => teams.RemoveMemberAsync(id, memberId);
}

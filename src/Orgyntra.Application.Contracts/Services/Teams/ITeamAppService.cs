using System;
using System.Threading.Tasks;
using Orgyntra.Dtos.Companies;
using Orgyntra.Dtos.Teams;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Orgyntra.Services.Teams;

public interface ITeamAppService : IApplicationService
{
    Task<ListResultDto<CompanyUnitDto>> GetListAsync();

    Task<CompanyUnitDto> CreateAsync(CompanyUnitInput input);

    Task RenameAsync(Guid id, CompanyUnitInput input);

    Task DeleteAsync(Guid id);

    /// <summary>Those who are in the team already are left as they are.</summary>
    Task AddMembersAsync(Guid id, TeamMembersInput input);

    Task RemoveMemberAsync(Guid id, Guid memberId);
}

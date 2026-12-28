using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Orgyntra.Companies;

public interface IDepartmentAppService : IApplicationService
{
    Task<ListResultDto<CompanyUnitDto>> GetListAsync();

    Task<CompanyUnitDto> CreateAsync(CompanyUnitInput input);

    Task RenameAsync(Guid id, CompanyUnitInput input);

    /// <summary>Its members stay in the company, without a department.</summary>
    Task DeleteAsync(Guid id);
}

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

public interface IMemberAppService : IApplicationService
{
    Task<PagedResultDto<MemberDto>> GetListAsync(MemberListInput input);

    Task UpdateAsync(Guid id, MemberUpdateInput input);

    Task RemoveAsync(Guid id);
}

public interface IInvitationAppService : IApplicationService
{
    Task<ListResultDto<InvitationDto>> GetListAsync();

    Task<InvitationLinkDto> CreateAsync(InvitationInput input);

    /// <summary>Makes a new link; the old one stops working.</summary>
    Task<InvitationLinkDto> RenewAsync(Guid id);

    Task CancelAsync(Guid id);
}

/// <summary>The side of the person who was invited.</summary>
public interface IInvitationAcceptanceAppService : IApplicationService
{
    Task<InvitationPreviewDto> PreviewAsync(InvitationTokenInput input);

    /// <summary>For someone without an account.</summary>
    Task<InvitationAcceptedDto> SignUpAsync(InvitationSignUpInput input);

    /// <summary>For the signed-in account.</summary>
    Task<InvitationAcceptedDto> AcceptAsync(InvitationTokenInput input);
}

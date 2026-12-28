using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Accounts;
using Orgyntra.Companies;
using Volo.Abp.Application.Dtos;

namespace Orgyntra.Controllers;

[Authorize]
[Route(Api + "/departments")]
public class DepartmentController(IDepartmentAppService departments) : OrgyntraController, IDepartmentAppService
{
    [HttpGet]
    public Task<ListResultDto<CompanyUnitDto>> GetListAsync() => departments.GetListAsync();

    [HttpPost]
    public Task<CompanyUnitDto> CreateAsync(CompanyUnitInput input) => departments.CreateAsync(input);

    [HttpPut("{id:guid}")]
    public Task RenameAsync(Guid id, CompanyUnitInput input) => departments.RenameAsync(id, input);

    [HttpDelete("{id:guid}")]
    public Task DeleteAsync(Guid id) => departments.DeleteAsync(id);
}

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

[Authorize]
[Route(Api + "/members")]
public class MemberController(IMemberAppService members) : OrgyntraController, IMemberAppService
{
    [HttpGet]
    public Task<PagedResultDto<MemberDto>> GetListAsync([FromQuery] MemberListInput input) => members.GetListAsync(input);

    [HttpPut("{id:guid}")]
    public Task UpdateAsync(Guid id, MemberUpdateInput input) => members.UpdateAsync(id, input);

    [HttpDelete("{id:guid}")]
    public Task RemoveAsync(Guid id) => members.RemoveAsync(id);
}

[Authorize]
[Route(Api + "/invitations")]
public class InvitationController(IInvitationAppService invitations) : OrgyntraController, IInvitationAppService
{
    [HttpGet]
    public Task<ListResultDto<InvitationDto>> GetListAsync() => invitations.GetListAsync();

    [HttpPost]
    public Task CreateAsync(InvitationInput input) => invitations.CreateAsync(input);

    [HttpPost("{id:guid}/resend")]
    public Task ResendAsync(Guid id) => invitations.ResendAsync(id);

    [HttpDelete("{id:guid}")]
    public Task CancelAsync(Guid id) => invitations.CancelAsync(id);
}

/// <summary>Opened with an invitation link; the first two need no account.</summary>
[Route(Api + "/invitation-acceptance")]
public class InvitationAcceptanceController(IInvitationAcceptanceAppService acceptance)
    : OrgyntraController, IInvitationAcceptanceAppService
{
    [AllowAnonymous]
    [HttpPost("preview")]
    public Task<InvitationPreviewDto> PreviewAsync(EmailTokenInput input) => acceptance.PreviewAsync(input);

    [AllowAnonymous]
    [HttpPost("sign-up")]
    public Task<InvitationAcceptedDto> SignUpAsync(InvitationSignUpInput input) => acceptance.SignUpAsync(input);

    [Authorize]
    [HttpPost]
    public Task<InvitationAcceptedDto> AcceptAsync(EmailTokenInput input) => acceptance.AcceptAsync(input);
}

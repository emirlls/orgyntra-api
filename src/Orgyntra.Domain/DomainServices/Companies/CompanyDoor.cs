using System;
using System.Threading.Tasks;
using Orgyntra.Common;
using Orgyntra.Constants;
using Orgyntra.DomainServices.Audit;
using Orgyntra.Entities.CompanyInvitations;
using Orgyntra.Entities.CompanyMembers;
using Orgyntra.Entities.CompanySuspensions;
using Orgyntra.Entities.Departments;
using Orgyntra.Entities.Teams;
using Orgyntra.Enums.Audit;
using Orgyntra.Enums.Companies;
using Orgyntra.Repositories.CompanyMembers;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.DomainServices.Companies;

/// <summary>How people get into a company after it was opened, and out of it.</summary>
public class CompanyDoor : DomainService
{
    private readonly IRepository<CompanyInvitation, Guid> _invitations;
    private readonly ICompanyMemberRepository _members;
    private readonly IRepository<TeamMember> _teamMembers;
    private readonly IRepository<Team, Guid> _teams;
    private readonly IRepository<Department, Guid> _departments;
    private readonly IIdentityUserRepository _users;
    private readonly IRepository<CompanySuspension, Guid> _suspensions;
    private readonly IDataFilter _dataFilter;
    private readonly AuditTrail _audit;

    public CompanyDoor(
        IRepository<CompanyInvitation, Guid> invitations,
        ICompanyMemberRepository members,
        IRepository<TeamMember> teamMembers,
        IRepository<Team, Guid> teams,
        IRepository<Department, Guid> departments,
        IIdentityUserRepository users,
        IRepository<CompanySuspension, Guid> suspensions,
        IDataFilter dataFilter,
        AuditTrail audit)
    {
        _invitations = invitations;
        _members = members;
        _teamMembers = teamMembers;
        _teams = teams;
        _departments = departments;
        _users = users;
        _suspensions = suspensions;
        _dataFilter = dataFilter;
        _audit = audit;
    }

    /// <summary>Invites an address to the current company.</summary>
    /// <returns>The invitation and the token of its link.</returns>
    public async Task<(CompanyInvitation Invitation, string Token)> InviteAsync(
        string email, CompanyRole role, Guid? departmentId, Guid? teamId)
    {
        var companyId = CurrentTenant.GetId();
        // Read through the company filter: another company's department or team is not found.
        if (departmentId is { } department)
        {
            await _departments.GetAsync(department);
        }

        if (teamId is { } team)
        {
            await _teams.GetAsync(team);
        }

        var normalizedEmail = EmailAddresses.Normalize(email);
        if (await FindUserAsync(normalizedEmail) is { } user && await _members.FindActiveAsync(companyId, user.Id) is not null)
        {
            throw new BusinessException(ErrorCodes.AlreadyMember);
        }

        if (await _invitations.AnyAsync(x => x.NormalizedEmail == normalizedEmail))
        {
            throw new BusinessException(ErrorCodes.AlreadyInvited);
        }

        var invitation = new CompanyInvitation(GuidGenerator.Create(), companyId, email, role, departmentId, teamId);
        var token = invitation.IssueToken(Clock.Now);
        await _invitations.InsertAsync(invitation, autoSave: true);
        await _audit.RecordAsync(AuditAction.MemberInvited, EmailAddresses.Cover(email), role: role);
        return (invitation, token);
    }

    /// <summary>
    /// Invites the first administrator to a company that nobody has joined. An earlier invitation, perhaps to a
    /// mistyped address, stops working.
    /// </summary>
    public async Task<(CompanyInvitation Invitation, string Token)> InviteFirstAdminAsync(string email)
    {
        if (await _members.AnyAsync())
        {
            throw new BusinessException(ErrorCodes.CompanyHasMembers);
        }

        await _invitations.DeleteAsync(x => true, autoSave: true);
        return await InviteAsync(email, CompanyRole.CompanyAdmin, null, null);
    }

    public async Task<(CompanyInvitation Invitation, string Token)> RenewInvitationAsync(Guid invitationId)
    {
        var invitation = await _invitations.GetAsync(invitationId);
        var token = invitation.IssueToken(Clock.Now);
        await _invitations.UpdateAsync(invitation, autoSave: true);
        await _audit.RecordAsync(AuditAction.InvitationResent, EmailAddresses.Cover(invitation.Email));
        return (invitation, token);
    }

    public async Task CancelInvitationAsync(Guid invitationId)
    {
        var invitation = await _invitations.GetAsync(invitationId);
        await _invitations.DeleteAsync(invitation);
        await _audit.RecordAsync(AuditAction.InvitationCancelled, EmailAddresses.Cover(invitation.Email));
    }

    /// <summary>Finds the open invitation of a link, whatever company is current.</summary>
    public async Task<CompanyInvitation> GetByTokenAsync(string token)
    {
        var hash = SecretToken.Hash(token);
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var invitation = await _invitations.FindAsync(x => x.TokenHash == hash);
            return invitation is not null && !invitation.IsExpired(Clock.Now)
                   && await _suspensions.FindAsync(invitation.TenantId!.Value) is null
                ? invitation
                : throw new BusinessException(ErrorCodes.InvitationInvalid);
        }
    }

    /// <summary>
    /// Uses the invitation up. When two requests bring the same link at once, the second fails on the deleted row and
    /// its account is rolled back with it.
    /// </summary>
    public async Task AcceptAsync(CompanyInvitation invitation, IdentityUser user)
    {
        if (!invitation.IsFor(user.Email))
        {
            throw new BusinessException(ErrorCodes.InvitationForOtherAddress);
        }

        var companyId = invitation.TenantId!.Value;
        using (CurrentTenant.Change(companyId))
        {
            var member = await _members.FindOfUserAsync(companyId, user.Id);
            if (member is { IsActive: true })
            {
                throw new BusinessException(ErrorCodes.AlreadyMember);
            }

            await _invitations.DeleteAsync(invitation, autoSave: true);
            if (member is null)
            {
                member = new CompanyMember(GuidGenerator.Create(), companyId, user.Id, invitation.Role);
                member.MoveTo(invitation.DepartmentId);
                await _members.InsertAsync(member, autoSave: true);
            }
            else
            {
                member.Rejoin(invitation.Role);
                member.MoveTo(invitation.DepartmentId);
                await _members.UpdateAsync(member, autoSave: true);
            }

            if (invitation.TeamId is { } teamId)
            {
                await _teamMembers.InsertAsync(new TeamMember(companyId, teamId, member.Id), autoSave: true);
            }

            await _audit.RecordAsync(AuditAction.MemberJoined, role: member.Role, actorId: user.Id);
        }
    }

    /// <summary>Changes a member of the current company; it never ends up without an administrator.</summary>
    public async Task<CompanyMember> ChangeAsync(Guid memberId, CompanyRole role, Guid? departmentId)
    {
        var member = await GetActiveAsync(memberId);
        if (departmentId is { } department)
        {
            await _departments.GetAsync(department);
        }

        if (role != CompanyRole.CompanyAdmin)
        {
            await EnsureAnotherAdminAsync(member);
        }

        if (member.Role != role)
        {
            await _audit.RecordAsync(AuditAction.MemberRoleChanged, subjectUserId: member.UserId, role: role);
        }

        if (member.DepartmentId != departmentId)
        {
            await _audit.RecordAsync(AuditAction.MemberMoved, subjectUserId: member.UserId);
        }

        member.ChangeRole(role);
        member.MoveTo(departmentId);
        return await _members.UpdateAsync(member, autoSave: true);
    }

    /// <summary>The account stays; the access and the teams go.</summary>
    public async Task RemoveAsync(Guid memberId)
    {
        var member = await GetActiveAsync(memberId);
        await EnsureAnotherAdminAsync(member);
        member.Deactivate();
        await _members.UpdateAsync(member, autoSave: true);
        await _teamMembers.DeleteAsync(x => x.MemberId == memberId, autoSave: true);
        await _audit.RecordAsync(AuditAction.MemberRemoved, subjectUserId: member.UserId);
    }

    private async Task<CompanyMember> GetActiveAsync(Guid memberId) => await _members.GetAsync(x => x.Id == memberId && x.IsActive);

    private async Task EnsureAnotherAdminAsync(CompanyMember member)
    {
        if (member.Role == CompanyRole.CompanyAdmin && !await _members.HasOtherAdminAsync(member.TenantId!.Value, member.Id))
        {
            throw new BusinessException(ErrorCodes.LastAdmin);
        }
    }

    private async Task<IdentityUser?> FindUserAsync(string normalizedEmail)
    {
        using (CurrentTenant.Change(null))
        {
            return await _users.FindByNormalizedEmailAsync(normalizedEmail, includeDetails: false);
        }
    }
}

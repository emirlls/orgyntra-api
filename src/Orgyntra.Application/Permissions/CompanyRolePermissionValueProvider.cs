using System.Security.Claims;
using System.Security.Principal;
using System.Threading.Tasks;
using Orgyntra.Enums.Companies;
using Orgyntra.Repositories.CompanyMembers;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Permissions;

/// <summary>
/// Inside a company: the permissions of the account's role there, read on every check, so a removed member loses
/// them at once even with a valid token. Outside of a company: platform permissions, for the platform administrator.
/// </summary>
public class CompanyRolePermissionValueProvider : PermissionValueProvider
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICompanyMemberRepository _members;

    public CompanyRolePermissionValueProvider(IPermissionStore permissionStore, ICurrentTenant currentTenant, ICompanyMemberRepository members)
        : base(permissionStore)
    {
        _currentTenant = currentTenant;
        _members = members;
    }

    public override string Name => "CompanyRole";

    public override async Task<PermissionGrantResult> CheckAsync(PermissionValueCheckContext context)
        => ToResult(await GetAccessAsync(context.Principal), context.Permission);

    public override async Task<MultiplePermissionGrantResult> CheckAsync(PermissionValuesCheckContext context)
    {
        var access = await GetAccessAsync(context.Principal);
        var results = new MultiplePermissionGrantResult();
        foreach (var permission in context.Permissions)
        {
            results.Result[permission.Name] = ToResult(access, permission);
        }

        return results;
    }

    private async Task<Access> GetAccessAsync(ClaimsPrincipal? principal)
    {
        if (principal?.FindUserId() is not { } userId)
        {
            return new Access(null, false);
        }

        return _currentTenant.Id is { } companyId
            ? new Access((await _members.FindActiveAsync(companyId, userId))?.Role, false)
            : new Access(null, PlatformAdmin.Is(principal));
    }

    private static PermissionGrantResult ToResult(Access access, PermissionDefinition permission)
    {
        var granted = access.Role is { } role
            ? CompanyRolePermissions.Allows(role, permission.Name)
            : access.IsPlatformAdmin && permission.Name.StartsWith(OrgyntraPermissions.Platform.Group + ".", System.StringComparison.Ordinal);
        return granted ? PermissionGrantResult.Granted : PermissionGrantResult.Undefined;
    }

    private sealed record Access(CompanyRole? Role, bool IsPlatformAdmin);
}

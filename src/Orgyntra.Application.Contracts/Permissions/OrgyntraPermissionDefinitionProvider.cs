using Orgyntra.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Permissions;

/// <summary>Company permissions exist only inside a company, platform permissions only outside of one.</summary>
public class OrgyntraPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var company = context.AddGroup(OrgyntraPermissions.Company.Group, Text(OrgyntraPermissions.Company.Group));
        foreach (var permission in new[]
                 {
                     OrgyntraPermissions.Company.Default, OrgyntraPermissions.Company.Manage,
                     OrgyntraPermissions.Company.ViewPeople, OrgyntraPermissions.Company.ManagePeople,
                     OrgyntraPermissions.Company.ManageSurveys, OrgyntraPermissions.Company.ViewReports,
                     OrgyntraPermissions.Company.ReviewThemes, OrgyntraPermissions.Company.ViewAuditLog
                 })
        {
            company.AddPermission(permission, Text(permission), MultiTenancySides.Tenant);
        }

        var platform = context.AddGroup(OrgyntraPermissions.Platform.Group, Text(OrgyntraPermissions.Platform.Group));
        foreach (var permission in new[] { OrgyntraPermissions.Platform.Companies, OrgyntraPermissions.Platform.ViewAuditLog })
        {
            platform.AddPermission(permission, Text(permission), MultiTenancySides.Host);
        }
    }

    private static LocalizableString Text(string permission) => LocalizableString.Create<OrgyntraResource>($"Permission:{permission}");
}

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
        company.AddPermission(OrgyntraPermissions.Company.Default, Text(OrgyntraPermissions.Company.Default), MultiTenancySides.Tenant)
            .AddChild(OrgyntraPermissions.Company.Manage, Text(OrgyntraPermissions.Company.Manage), MultiTenancySides.Tenant);

        var platform = context.AddGroup(OrgyntraPermissions.Platform.Group, Text(OrgyntraPermissions.Platform.Group));
        platform.AddPermission(OrgyntraPermissions.Platform.Companies, Text(OrgyntraPermissions.Platform.Companies), MultiTenancySides.Host);
    }

    private static LocalizableString Text(string permission) => LocalizableString.Create<OrgyntraResource>($"Permission:{permission}");
}

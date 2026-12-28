using System;
using System.Collections.Generic;
using System.Linq;
using Orgyntra.Enums.Companies;

namespace Orgyntra.Permissions;

/// <summary>
/// The one place that says what each company role may do. It is code, not data: a role change or a removed member
/// takes effect on the next request, and no grants have to be kept in step.
/// </summary>
public static class CompanyRolePermissions
{
    private static readonly string[] EveryMember = [OrgyntraPermissions.Company.Default];

    private static readonly Dictionary<CompanyRole, HashSet<string>> ByRole = new()
    {
        [CompanyRole.CompanyAdmin] = 
        [
            .. EveryMember,
            OrgyntraPermissions.Company.Manage,
            OrgyntraPermissions.Company.ViewPeople,
            OrgyntraPermissions.Company.ManagePeople,
            OrgyntraPermissions.Company.ManageSurveys,
            OrgyntraPermissions.Company.ViewReports,
            OrgyntraPermissions.Company.ReviewThemes,
            OrgyntraPermissions.Company.ViewAuditLog
        ],
        [CompanyRole.PeopleOps] = 
        [
            .. EveryMember,
            OrgyntraPermissions.Company.ViewPeople,
            OrgyntraPermissions.Company.ManageSurveys,
            OrgyntraPermissions.Company.ViewReports,
            OrgyntraPermissions.Company.ReviewThemes
        ],
        [CompanyRole.ReportViewer] = [.. EveryMember, OrgyntraPermissions.Company.ViewReports],
        [CompanyRole.Employee] = [.. EveryMember]
    };

    public static bool Allows(CompanyRole role, string permission)
        => ByRole.TryGetValue(role, out var permissions) && permissions.Contains(permission);

    public static IReadOnlyList<string> Of(CompanyRole role)
        => ByRole.TryGetValue(role, out var permissions) ? permissions.Order(StringComparer.Ordinal).ToList() : [];
}

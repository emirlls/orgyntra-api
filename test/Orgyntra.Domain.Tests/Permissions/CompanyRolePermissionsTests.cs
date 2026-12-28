using System;
using System.Linq;
using Orgyntra.Enums.Companies;
using Shouldly;
using Xunit;

namespace Orgyntra.Permissions;

public class CompanyRolePermissionsTests
{
    [Fact]
    public void Every_role_sees_its_company_and_only_the_admin_manages_it()
    {
        foreach (var role in Enum.GetValues<CompanyRole>())
        {
            CompanyRolePermissions.Allows(role, OrgyntraPermissions.Company.Default).ShouldBeTrue();
            CompanyRolePermissions.Allows(role, OrgyntraPermissions.Company.Manage).ShouldBe(role == CompanyRole.CompanyAdmin);
        }
    }

    [Fact]
    public void No_company_role_holds_a_platform_permission()
    {
        foreach (var role in Enum.GetValues<CompanyRole>())
        {
            CompanyRolePermissions.Of(role).ShouldAllBe(p => !p.StartsWith(OrgyntraPermissions.Platform.Group));
        }
    }

    [Fact]
    public void Everyone_but_employees_sees_reports_and_a_report_viewer_nothing_else()
    {
        foreach (var role in Enum.GetValues<CompanyRole>())
        {
            CompanyRolePermissions.Allows(role, OrgyntraPermissions.Company.ViewReports).ShouldBe(role != CompanyRole.Employee);
        }

        CompanyRolePermissions.Of(CompanyRole.ReportViewer).ShouldBe([OrgyntraPermissions.Company.Default, OrgyntraPermissions.Company.ViewReports]);
    }

    [Fact]
    public void Only_the_admin_and_people_operations_review_themes()
        => Enum.GetValues<CompanyRole>().Where(r => CompanyRolePermissions.Allows(r, OrgyntraPermissions.Company.ReviewThemes))
            .ShouldBe([CompanyRole.CompanyAdmin, CompanyRole.PeopleOps]);

    [Fact]
    public void An_unknown_role_holds_nothing()
        => CompanyRolePermissions.Of((CompanyRole)99).ShouldBeEmpty();
}

namespace Orgyntra.Permissions;

public static class OrgyntraPermissions
{
    /// <summary>Permissions a member holds inside a company, decided by <see cref="CompanyRolePermissions"/>.</summary>
    public static class Company
    {
        public const string Group = "Orgyntra.Company";
        public const string Default = Group + ".Default";
        public const string Manage = Group + ".Manage";

        /// <summary>Members, departments and teams; needed to choose whom to invite to a survey.</summary>
        public const string ViewPeople = Group + ".ViewPeople";
        public const string ManagePeople = Group + ".ManagePeople";
        public const string ManageSurveys = Group + ".ManageSurveys";
        public const string ViewReports = Group + ".ViewReports";

        /// <summary>Reading the themes the model wrote and deciding which of them the reports show.</summary>
        public const string ReviewThemes = Group + ".ReviewThemes";
        public const string ViewAuditLog = Group + ".ViewAuditLog";
    }

    /// <summary>Permissions of the platform administrator, who has no access to a company's content.</summary>
    public static class Platform
    {
        public const string Group = "Orgyntra.Platform";
        public const string Companies = Group + ".Companies";
        public const string ViewAuditLog = Group + ".ViewAuditLog";
    }
}

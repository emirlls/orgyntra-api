namespace Orgyntra.Permissions;

public static class OrgyntraPermissions
{
    /// <summary>Permissions a member holds inside a company, decided by <see cref="CompanyRolePermissions"/>.</summary>
    public static class Company
    {
        public const string Group = "Orgyntra.Company";
        public const string Default = Group + ".Default";
        public const string Manage = Group + ".Manage";
    }

    /// <summary>Permissions of the platform administrator, who has no access to a company's content.</summary>
    public static class Platform
    {
        public const string Group = "Orgyntra.Platform";
        public const string Companies = Group + ".Companies";
    }
}

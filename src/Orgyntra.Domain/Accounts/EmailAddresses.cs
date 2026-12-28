namespace Orgyntra.Accounts;

public static class EmailAddresses
{
    /// <summary>The same form ASP.NET Identity stores, so the two can be compared.</summary>
    public static string Normalize(string email) => email.Trim().ToUpperInvariant();
}

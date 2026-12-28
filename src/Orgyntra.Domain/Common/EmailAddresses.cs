namespace Orgyntra.Common;

public static class EmailAddresses
{
    /// <summary>The same form ASP.NET Identity stores, so the two can be compared.</summary>
    public static string Normalize(string email) => email.Trim().ToUpperInvariant();

    /// <summary>Enough to recognise an address one knows: "a***@example.com".</summary>
    public static string Cover(string email)
    {
        email = email.Trim();
        return $"{email[..1]}***{email[email.LastIndexOf('@')..]}";
    }
}

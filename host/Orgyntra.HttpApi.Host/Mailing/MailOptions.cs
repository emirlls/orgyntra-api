using MailKit.Security;

namespace Orgyntra.Mailing;

public class MailOptions
{
    public const string Section = "Mail";

    public string? Host { get; set; }

    public int Port { get; set; } = 587;

    public SecureSocketOptions Security { get; set; } = SecureSocketOptions.StartTls;

    public string? UserName { get; set; }

    public string? Password { get; set; }

    public string? FromAddress { get; set; }

    public string FromName { get; set; } = "Orgyntra";

    /// <summary>For development: messages are written here as .eml files instead of being sent.</summary>
    public string? PickupDirectory { get; set; }
}

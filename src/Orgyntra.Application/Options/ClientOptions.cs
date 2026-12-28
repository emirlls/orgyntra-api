namespace Orgyntra.Options;

public class ClientOptions
{
    public const string Section = "App";

    /// <summary>Address of the web client; links in e-mails lead there.</summary>
    public string ClientUrl { get; set; } = default!;
}

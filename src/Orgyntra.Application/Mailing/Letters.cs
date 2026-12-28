using System.Net;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Orgyntra.Localization;
using Volo.Abp.DependencyInjection;

namespace Orgyntra.Mailing;

public class ClientOptions
{
    public const string Section = "App";

    /// <summary>Address of the web client; links in e-mails lead there.</summary>
    public string ClientUrl { get; set; } = default!;
}

/// <summary>
/// Every e-mail the application writes, in the language of the request. Secrets stand after the # of a link, which
/// browsers do not send to any server.
/// </summary>
public class Letters : ITransientDependency
{
    private readonly IMailer _mailer;
    private readonly IStringLocalizer<OrgyntraResource> _texts;
    private readonly string _clientUrl;

    public Letters(IMailer mailer, IStringLocalizer<OrgyntraResource> texts, IOptions<ClientOptions> options)
    {
        _mailer = mailer;
        _texts = texts;
        _clientUrl = options.Value.ClientUrl.TrimEnd('/');
    }

    public Task SendOpenCompanyAsync(string to, string token) => SendAsync(to, "OpenCompany", $"open-company#{token}");

    public Task SendAccountExistsAsync(string to) => SendAsync(to, "AccountExists", "login");

    public Task SendPasswordResetAsync(string to, string token) => SendAsync(to, "PasswordReset", $"reset-password#{token}");

    public Task SendCompanyInvitationAsync(string to, string companyName, string token)
        => SendAsync(to, "CompanyInvitation", $"invite#{token}", companyName);

    private Task SendAsync(string to, string letter, string path, params object[] arguments)
    {
        var subject = _texts[$"Mail:{letter}:Subject", arguments].Value;
        var body = _texts[$"Mail:{letter}:Body", arguments].Value;
        var action = _texts[$"Mail:{letter}:Action"].Value;
        var footnote = _texts[$"Mail:{letter}:Footnote"].Value;
        var url = $"{_clientUrl}/{path}";

        // Names in these texts are written by people, so all of it is encoded.
        var html = $"""
            <div style="font-family:Arial,sans-serif;font-size:16px;line-height:1.5;color:#1a2438;max-width:32rem">
            <h1 style="font-size:22px;color:#17306b">{Encode(subject)}</h1>
            <p>{Encode(body)}</p>
            <p><a href="{Encode(url)}" style="display:inline-block;background:#24489c;color:#ffffff;padding:12px 20px;border-radius:6px;text-decoration:none;font-weight:bold">{Encode(action)}</a></p>
            <p style="font-size:14px;color:#56637a">{Encode(footnote)}</p>
            </div>
            """;
        return _mailer.SendAsync(new Mail(to, subject, $"{body}\n\n{action}: {url}\n\n{footnote}\n", html));
    }

    private static string Encode(string text) => WebUtility.HtmlEncode(text);
}

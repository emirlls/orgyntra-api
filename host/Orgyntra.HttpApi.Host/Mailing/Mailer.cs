using System;
using System.IO;
using System.Net.Sockets;
using System.Threading.Tasks;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using Orgyntra.Constants;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace Orgyntra.Mailing;

public class Mailer : IMailer, ITransientDependency
{
    private readonly MailOptions _options;
    private readonly ILogger<Mailer> _logger;

    public Mailer(IOptions<MailOptions> options, ILogger<Mailer> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task SendAsync(Mail mail)
    {
        using var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_options.FromName, _options.FromAddress!));
        message.To.Add(MailboxAddress.Parse(mail.To));
        message.Subject = mail.Subject;
        message.Body = new BodyBuilder { TextBody = mail.Text, HtmlBody = mail.Html }.ToMessageBody();

        if (!string.IsNullOrEmpty(_options.PickupDirectory))
        {
            Directory.CreateDirectory(_options.PickupDirectory);
            await message.WriteToAsync(Path.Combine(_options.PickupDirectory, $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fffffff}.eml"));
            return;
        }

        try
        {
            using var client = new SmtpClient { Timeout = 15_000 };
            await client.ConnectAsync(_options.Host!, _options.Port, _options.Security);
            if (!string.IsNullOrEmpty(_options.UserName))
            {
                await client.AuthenticateAsync(_options.UserName, _options.Password ?? "");
            }

            await client.SendAsync(message);
            await client.DisconnectAsync(quit: true);
        }
        catch (Exception exception) when (exception is CommandException or ProtocolException or AuthenticationException
                                              or SslHandshakeException or SocketException or IOException or OperationCanceledException or TimeoutException)
        {
            // Server answers can repeat the recipient's address, so only the kind of error is logged.
            _logger.LogError("A mail was not sent: {Error}", exception.GetType().Name);
            throw new BusinessException(ErrorCodes.MailNotSent);
        }
    }
}

using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Orgyntra.Constants;
using Orgyntra.Mailing;
using Volo.Abp;

namespace Orgyntra.Infrastructure;

/// <summary>Keeps what the application sends instead of sending it.</summary>
public partial class TestMailbox : IMailer
{
    private readonly ConcurrentQueue<Mail> _mails = new();
    private readonly ConcurrentDictionary<string, bool> _refused = new();

    /// <summary>The mail server will not take mail for this address.</summary>
    public void Refuse(string address) => _refused[address] = true;

    public Task SendAsync(Mail mail)
    {
        if (_refused.ContainsKey(mail.To))
        {
            throw new BusinessException(ErrorCodes.MailNotSent);
        }

        _mails.Enqueue(mail);
        return Task.CompletedTask;
    }

    public List<Mail> To(string address)
        => _mails.Where(m => string.Equals(m.To, address, System.StringComparison.OrdinalIgnoreCase)).ToList();

    /// <summary>The token of the link in the newest mail to the address.</summary>
    public string TokenFor(string address) => Token().Match(To(address).Last().Text).Groups[1].Value;

    [GeneratedRegex("#([0-9a-f]{64})")]
    private static partial Regex Token();
}

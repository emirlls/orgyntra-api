using System.Threading.Tasks;

namespace Orgyntra.Mailing;

public sealed record Mail(string To, string Subject, string Text, string Html);

public interface IMailer
{
    /// <exception cref="Volo.Abp.BusinessException">The mail server did not take the message.</exception>
    Task SendAsync(Mail mail);
}

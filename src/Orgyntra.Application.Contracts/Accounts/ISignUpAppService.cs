using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Orgyntra.Accounts;

/// <summary>Opening a company in two steps: prove the e-mail address, then fill in the rest.</summary>
public interface ISignUpAppService : IApplicationService
{
    Task<SignUpStatusDto> GetStatusAsync();

    /// <summary>Sends the link. Answers the same whether or not the address has an account.</summary>
    Task RequestAsync(EmailInput input);

    /// <summary>The address a link was sent to.</summary>
    Task<EmailLinkDto> PreviewAsync(EmailTokenInput input);

    /// <summary>Opens the company together with the account of its first administrator.</summary>
    Task<SignUpResultDto> SignUpAsync(SignUpInput input);
}

public interface IPasswordResetAppService : IApplicationService
{
    /// <summary>Answers the same whether or not the address has an account.</summary>
    Task RequestAsync(EmailInput input);

    /// <summary>Sets the password and ends the account's sessions on every device.</summary>
    Task ResetAsync(PasswordResetInput input);
}

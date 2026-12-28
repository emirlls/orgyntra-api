using System.Threading.Tasks;
using Orgyntra.Dtos.Accounts;
using Volo.Abp.Application.Services;

namespace Orgyntra.Services.Accounts;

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

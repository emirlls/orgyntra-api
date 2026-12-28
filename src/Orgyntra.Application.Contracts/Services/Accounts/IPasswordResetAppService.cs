using System.Threading.Tasks;
using Orgyntra.Dtos.Accounts;
using Volo.Abp.Application.Services;

namespace Orgyntra.Services.Accounts;

public interface IPasswordResetAppService : IApplicationService
{
    /// <summary>Answers the same whether or not the address has an account.</summary>
    Task RequestAsync(EmailInput input);

    /// <summary>Sets the password and ends the account's sessions on every device.</summary>
    Task ResetAsync(PasswordResetInput input);
}

using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Orgyntra.Accounts;

public interface ISignUpAppService : IApplicationService
{
    Task<SignUpStatusDto> GetStatusAsync();

    /// <summary>Opens a company together with the account of its first administrator.</summary>
    Task<SignUpResultDto> SignUpAsync(SignUpInput input);
}

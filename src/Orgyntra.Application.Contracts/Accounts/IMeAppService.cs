using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Orgyntra.Accounts;

public interface IMeAppService : IApplicationService
{
    /// <summary>The signed-in account and the companies it can work in.</summary>
    Task<MeDto> GetAsync();
}

using System.Threading.Tasks;
using Orgyntra.Dtos.Accounts;
using Volo.Abp.Application.Services;

namespace Orgyntra.Services.Accounts;

public interface IMeAppService : IApplicationService
{
    /// <summary>The signed-in account and the companies it can work in.</summary>
    Task<MeDto> GetAsync();
}

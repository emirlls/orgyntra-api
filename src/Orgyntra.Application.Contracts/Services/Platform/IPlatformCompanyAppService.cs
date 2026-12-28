using System.Threading.Tasks;
using Orgyntra.Dtos.Platform;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Orgyntra.Services.Platform;

/// <summary>Numbers about companies for the platform administrator, never their content.</summary>
public interface IPlatformCompanyAppService : IApplicationService
{
    Task<PagedResultDto<PlatformCompanyDto>> GetListAsync(PlatformCompanyListInput input);
}

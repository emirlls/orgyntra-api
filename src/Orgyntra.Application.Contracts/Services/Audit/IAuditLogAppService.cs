using System.Threading.Tasks;
using Orgyntra.Dtos.Audit;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Orgyntra.Services.Audit;

/// <summary>Administrative actions, the newest first. Taking part in a survey is not among them.</summary>
public interface IAuditLogAppService : IApplicationService
{
    /// <summary>Of the current company.</summary>
    Task<PagedResultDto<AuditEntryDto>> GetListAsync(PagedResultRequestDto input);

    /// <summary>Of the platform administrators, without what happens inside the companies.</summary>
    Task<PagedResultDto<AuditEntryDto>> GetPlatformListAsync(PagedResultRequestDto input);
}

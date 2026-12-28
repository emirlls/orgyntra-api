using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Dtos.Audit;
using Orgyntra.Services.Audit;
using Volo.Abp.Application.Dtos;

namespace Orgyntra.Controllers.Audit;

[Authorize]
[Route(Api)]
public class AuditLogController : OrgyntraController, IAuditLogAppService
{
    private readonly IAuditLogAppService _log;

    public AuditLogController(IAuditLogAppService log)
    {
        _log = log;
    }

    [HttpGet("audit-log")]
    public Task<PagedResultDto<AuditEntryDto>> GetListAsync([FromQuery] PagedResultRequestDto input) => _log.GetListAsync(input);

    [HttpGet("platform/audit-log")]
    public Task<PagedResultDto<AuditEntryDto>> GetPlatformListAsync([FromQuery] PagedResultRequestDto input) => _log.GetPlatformListAsync(input);
}

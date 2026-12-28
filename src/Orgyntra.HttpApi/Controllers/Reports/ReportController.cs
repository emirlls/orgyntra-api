using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Dtos.Reports;
using Orgyntra.Services.Reports;
using Volo.Abp.Application.Dtos;

namespace Orgyntra.Controllers.Reports;

[Authorize]
[Route(Api + "/reports")]
public class ReportController(IReportAppService reports) : OrgyntraController, IReportAppService
{
    [HttpGet]
    public Task<PagedResultDto<ReportListItemDto>> GetListAsync([FromQuery] PagedResultRequestDto input) => reports.GetListAsync(input);

    [HttpGet("{id:guid}")]
    public Task<ReportDto> GetAsync(Guid id) => reports.GetAsync(id);
}

using System;
using System.Threading.Tasks;
using Orgyntra.Dtos.Reports;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Orgyntra.Services.Reports;

/// <summary>Results of closed surveys. Before the end there are none, for anybody.</summary>
public interface IReportAppService : IApplicationService
{
    /// <summary>The latest first.</summary>
    Task<PagedResultDto<ReportListItemDto>> GetListAsync(PagedResultRequestDto input);

    Task<ReportDto> GetAsync(Guid id);
}

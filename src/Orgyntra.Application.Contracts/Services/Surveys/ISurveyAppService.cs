using System;
using System.Threading.Tasks;
using Orgyntra.Dtos.Surveys;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Orgyntra.Services.Surveys;

public interface ISurveyAppService : IApplicationService
{
    /// <summary>Newest first.</summary>
    Task<PagedResultDto<SurveyListItemDto>> GetListAsync(PagedResultRequestDto input);

    Task<SurveyDto> GetAsync(Guid id);

    Task<SurveyDto> CreateAsync(SurveyCreateInput input);

    /// <summary>Replaces the whole draft, its questions included.</summary>
    Task<SurveyDto> UpdateAsync(Guid id, SurveyUpdateInput input);

    /// <summary>Only a draft.</summary>
    Task DeleteAsync(Guid id);

    Task PublishAsync(Guid id);

    Task MoveEndAsync(Guid id, SurveyEndInput input);

    Task CloseAsync(Guid id);
}

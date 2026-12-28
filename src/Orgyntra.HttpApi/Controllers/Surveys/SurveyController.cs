using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Dtos.Surveys;
using Orgyntra.Services.Surveys;
using Volo.Abp.Application.Dtos;

namespace Orgyntra.Controllers.Surveys;

[Authorize]
[Route(Api + "/surveys")]
public class SurveyController(ISurveyAppService surveys) : OrgyntraController, ISurveyAppService
{
    [HttpGet]
    public Task<PagedResultDto<SurveyListItemDto>> GetListAsync([FromQuery] PagedResultRequestDto input) => surveys.GetListAsync(input);

    [HttpGet("{id:guid}")]
    public Task<SurveyDto> GetAsync(Guid id) => surveys.GetAsync(id);

    [HttpPost]
    public Task<SurveyDto> CreateAsync(SurveyCreateInput input) => surveys.CreateAsync(input);

    [HttpPut("{id:guid}")]
    public Task<SurveyDto> UpdateAsync(Guid id, SurveyUpdateInput input) => surveys.UpdateAsync(id, input);

    [HttpDelete("{id:guid}")]
    public Task DeleteAsync(Guid id) => surveys.DeleteAsync(id);

    [HttpPost("{id:guid}/publish")]
    public Task PublishAsync(Guid id) => surveys.PublishAsync(id);

    [HttpPut("{id:guid}/end")]
    public Task MoveEndAsync(Guid id, SurveyEndInput input) => surveys.MoveEndAsync(id, input);

    [HttpPost("{id:guid}/close")]
    public Task CloseAsync(Guid id) => surveys.CloseAsync(id);
}

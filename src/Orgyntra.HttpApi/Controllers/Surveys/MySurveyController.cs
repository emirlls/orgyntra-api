using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Dtos.Surveys;
using Orgyntra.Services.Surveys;
using Volo.Abp.Application.Dtos;

namespace Orgyntra.Controllers.Surveys;

[Authorize]
[Route(Api + "/my-surveys")]
public class MySurveyController(IMySurveyAppService surveys) : OrgyntraController, IMySurveyAppService
{
    [HttpGet]
    public Task<ListResultDto<MySurveyDto>> GetListAsync() => surveys.GetListAsync();

    [HttpGet("{id:guid}")]
    public Task<MySurveyDetailsDto> GetAsync(Guid id) => surveys.GetAsync(id);

    [HttpPut("{id:guid}/answers")]
    public Task AnswerAsync(Guid id, AnswersInput input) => surveys.AnswerAsync(id, input);

    [HttpPost("join")]
    public Task<SurveyJoinedDto> JoinAsync(SurveyJoinInput input) => surveys.JoinAsync(input);
}

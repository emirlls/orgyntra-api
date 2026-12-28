using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Dtos.Insights;
using Orgyntra.Services.Insights;

namespace Orgyntra.Controllers.Insights;

[Authorize]
[Route(Api)]
public class ThemeController(IThemeAppService themes) : OrgyntraController, IThemeAppService
{
    [HttpGet("surveys/{surveyId:guid}/themes")]
    public Task<ThemeReviewDto> GetReviewAsync(Guid surveyId) => themes.GetReviewAsync(surveyId);

    [HttpPost("surveys/{surveyId:guid}/analysis/restart")]
    public Task RestartAnalysisAsync(Guid surveyId) => themes.RestartAnalysisAsync(surveyId);

    [HttpPost("themes/{id:guid}/publish")]
    public Task PublishAsync(Guid id, ThemeTextInput input) => themes.PublishAsync(id, input);

    [HttpPost("themes/{id:guid}/reject")]
    public Task RejectAsync(Guid id) => themes.RejectAsync(id);
}

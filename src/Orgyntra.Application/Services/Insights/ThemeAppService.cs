using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Orgyntra.DomainServices.Audit;
using Orgyntra.DomainServices.Insights;
using Orgyntra.Dtos.Insights;
using Orgyntra.Entities.InsightThemes;
using Orgyntra.Enums.Audit;
using Orgyntra.Permissions;
using Orgyntra.Repositories.AnalysisRuns;
using Orgyntra.Repositories.Surveys;
using Volo.Abp.Domain.Repositories;

namespace Orgyntra.Services.Insights;

[Authorize(OrgyntraPermissions.Company.ReviewThemes)]
public class ThemeAppService : OrgyntraAppService, IThemeAppService
{
    private readonly IRepository<InsightTheme, Guid> _themes;
    private readonly IAnalysisRunRepository _runs;
    private readonly ISurveyRepository _surveys;
    private readonly AnalysisQueue _queue;
    private readonly AuditTrail _audit;

    public ThemeAppService(
        IRepository<InsightTheme, Guid> themes, IAnalysisRunRepository runs, ISurveyRepository surveys, AnalysisQueue queue, AuditTrail audit)
    {
        _themes = themes;
        _runs = runs;
        _surveys = surveys;
        _queue = queue;
        _audit = audit;
    }

    public async Task<ThemeReviewDto> GetReviewAsync(Guid surveyId)
    {
        var run = await _runs.GetAsync(surveyId);
        return new ThemeReviewDto
        {
            SurveyTitle = (await _surveys.GetAsync(surveyId, includeDetails: false)).Title,
            Analysis = run.Status,
            FinishedAt = run.FinishedAt,
            Themes = ThemeDtos.From(await _themes.GetListAsync(t => t.SurveyId == surveyId))
        };
    }

    public async Task PublishAsync(Guid id, ThemeTextInput input)
    {
        var theme = await _themes.GetAsync(id);
        theme.Publish(input.Title, input.Summary);
        await _themes.UpdateAsync(theme);
        await RecordAsync(AuditAction.ThemePublished, theme.SurveyId);
    }

    public async Task RejectAsync(Guid id)
    {
        var theme = await _themes.GetAsync(id);
        theme.Reject();
        await _themes.UpdateAsync(theme);
        await RecordAsync(AuditAction.ThemeRejected, theme.SurveyId);
    }

    public async Task RestartAnalysisAsync(Guid surveyId)
    {
        await _queue.RestartAsync(surveyId);
        await RecordAsync(AuditAction.AnalysisRestarted, surveyId);
    }

    /// <summary>Names the survey and not the theme: a theme can be rejected because its text gives somebody away.</summary>
    private async Task RecordAsync(AuditAction action, Guid surveyId)
        => await _audit.RecordAsync(action, (await _surveys.GetAsync(surveyId, includeDetails: false)).Title);
}

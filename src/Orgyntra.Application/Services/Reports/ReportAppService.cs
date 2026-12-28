using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Orgyntra.Dtos.Reports;
using Orgyntra.Entities.InsightThemes;
using Orgyntra.Entities.SurveyResults;
using Orgyntra.Entities.Surveys;
using Orgyntra.Enums.Insights;
using Orgyntra.Enums.Surveys;
using Orgyntra.Permissions;
using Orgyntra.Repositories.AnalysisRuns;
using Orgyntra.Repositories.Surveys;
using Orgyntra.Services.Insights;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;

namespace Orgyntra.Services.Reports;

[Authorize(OrgyntraPermissions.Company.ViewReports)]
public class ReportAppService : OrgyntraAppService, IReportAppService
{
    private readonly ISurveyRepository _surveys;
    private readonly IRepository<SurveyResultGroup, Guid> _groups;
    private readonly IRepository<SurveyTally, Guid> _tallies;
    private readonly IRepository<InsightTheme, Guid> _themes;
    private readonly IAnalysisRunRepository _runs;
    private readonly IPermissionChecker _permissions;

    public ReportAppService(
        ISurveyRepository surveys,
        IRepository<SurveyResultGroup, Guid> groups,
        IRepository<SurveyTally, Guid> tallies,
        IRepository<InsightTheme, Guid> themes,
        IAnalysisRunRepository runs,
        IPermissionChecker permissions)
    {
        _surveys = surveys;
        _groups = groups;
        _tallies = tallies;
        _themes = themes;
        _runs = runs;
        _permissions = permissions;
    }

    public async Task<PagedResultDto<ReportListItemDto>> GetListAsync(PagedResultRequestDto input)
    {
        var closed = (await _surveys.GetQueryableAsync()).Where(s => s.Status == SurveyStatus.Closed);
        var items = await AsyncExecuter.ToListAsync(closed
            .OrderByDescending(s => s.EndsAt).ThenBy(s => s.Id).Skip(input.SkipCount).Take(input.MaxResultCount)
            .Select(s => new ReportListItemDto
            {
                Id = s.Id,
                Title = s.Title,
                EndsAt = s.EndsAt!.Value,
                InvitedCount = s.InvitedCount ?? 0,
                ResponseCount = s.ResponseCount ?? 0
            }));
        await CountDraftsAsync(items);
        return new PagedResultDto<ReportListItemDto>(await AsyncExecuter.CountAsync(closed), items);
    }

    public async Task<ReportDto> GetAsync(Guid id)
    {
        var survey = await _surveys.GetAsync(id);
        // Not even that it exists: a report viewer has nothing to do with surveys that are being prepared.
        if (survey.Status != SurveyStatus.Closed)
        {
            throw new EntityNotFoundException(typeof(Survey), id);
        }

        var groups = await _groups.GetListAsync(g => g.SurveyId == id);
        var groupIds = groups.Select(g => g.Id).ToList();
        var report = ReportCalculator.Calculate(survey, groups, await _tallies.GetListAsync(t => groupIds.Contains(t.GroupId)));
        report.Analysis = (await _runs.FindAsync(id))?.Status;
        report.Themes = ThemeDtos.From(await _themes.GetListAsync(t => t.SurveyId == id && t.Status == ThemeStatus.Published));
        await CountDraftsAsync([report]);
        return report;
    }

    private async Task CountDraftsAsync(IReadOnlyCollection<ReportListItemDto> reports)
    {
        if (!await _permissions.IsGrantedAsync(OrgyntraPermissions.Company.ReviewThemes))
        {
            return;
        }

        var ids = reports.Select(r => r.Id).ToList();
        var counts = await AsyncExecuter.ToListAsync((await _themes.GetQueryableAsync())
            .Where(t => ids.Contains(t.SurveyId) && t.Status == ThemeStatus.Draft)
            .GroupBy(t => t.SurveyId).Select(g => new { SurveyId = g.Key, Count = g.Count() }));
        foreach (var report in reports)
        {
            report.ThemesToReview = counts.FirstOrDefault(c => c.SurveyId == report.Id)?.Count ?? 0;
        }
    }
}

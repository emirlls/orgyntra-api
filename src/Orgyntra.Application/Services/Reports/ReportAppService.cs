using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Orgyntra.Dtos.Reports;
using Orgyntra.Entities.SurveyResults;
using Orgyntra.Entities.Surveys;
using Orgyntra.Enums.Surveys;
using Orgyntra.Permissions;
using Orgyntra.Repositories.Surveys;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;

namespace Orgyntra.Services.Reports;

[Authorize(OrgyntraPermissions.Company.ViewReports)]
public class ReportAppService : OrgyntraAppService, IReportAppService
{
    private readonly ISurveyRepository _surveys;
    private readonly IRepository<SurveyResultGroup, Guid> _groups;
    private readonly IRepository<SurveyTally, Guid> _tallies;

    public ReportAppService(ISurveyRepository surveys, IRepository<SurveyResultGroup, Guid> groups, IRepository<SurveyTally, Guid> tallies)
    {
        _surveys = surveys;
        _groups = groups;
        _tallies = tallies;
    }

    public async Task<PagedResultDto<ReportListItemDto>> GetListAsync(PagedResultRequestDto input)
    {
        var closed = (await _surveys.GetQueryableAsync()).Where(s => s.Status == SurveyStatus.Closed);
        return new PagedResultDto<ReportListItemDto>(
            await AsyncExecuter.CountAsync(closed),
            await AsyncExecuter.ToListAsync(closed
                .OrderByDescending(s => s.EndsAt).ThenBy(s => s.Id).Skip(input.SkipCount).Take(input.MaxResultCount)
                .Select(s => new ReportListItemDto
                {
                    Id = s.Id,
                    Title = s.Title,
                    EndsAt = s.EndsAt!.Value,
                    InvitedCount = s.InvitedCount ?? 0,
                    ResponseCount = s.ResponseCount ?? 0
                })));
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
        return ReportCalculator.Calculate(survey, groups, await _tallies.GetListAsync(t => groupIds.Contains(t.GroupId)));
    }
}

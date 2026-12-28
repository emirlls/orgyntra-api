using System;
using System.Threading.Tasks;
using Orgyntra.Entities.AnalysisRuns;
using Orgyntra.Repositories.AnalysisRuns;
using Orgyntra.Repositories.SurveyComments;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.DomainServices.Insights;

/// <summary>Holds the closed surveys whose written answers are to be analysed.</summary>
public class AnalysisQueue : DomainService
{
    private readonly IAnalysisRunRepository _runs;
    private readonly ISurveyCommentRepository _comments;

    public AnalysisQueue(IAnalysisRunRepository runs, ISurveyCommentRepository comments)
    {
        _runs = runs;
        _comments = comments;
    }

    /// <summary>Does nothing for a survey in which nobody wrote anything.</summary>
    public async Task AddAsync(Guid surveyId)
    {
        if (await _comments.AnyAsync(c => c.SurveyId == surveyId))
        {
            await _runs.InsertAsync(new AnalysisRun(surveyId, CurrentTenant.GetId(), Clock.Now), autoSave: true);
        }
    }

    public async Task RestartAsync(Guid surveyId)
    {
        var run = await _runs.GetAsync(surveyId);
        run.Restart(Clock.Now);
        await _runs.UpdateAsync(run);
    }
}

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Orgyntra.Entities.AnalysisRuns;
using Orgyntra.Repositories.AnalysisRuns;
using Volo.Abp.Domain.Services;
using Volo.Abp.Uow;

namespace Orgyntra.DomainServices.Insights;

/// <summary>Takes the written answers of a closed survey from waiting to drafts of themes.</summary>
public class AnalysisDesk : DomainService
{
    private readonly IAnalysisRunRepository _runs;
    private readonly CommentSorter _sorter;
    private readonly ThemeDrafter _drafter;
    private readonly IInsightModel _model;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public AnalysisDesk(
        IAnalysisRunRepository runs,
        CommentSorter sorter,
        ThemeDrafter drafter,
        IInsightModel model,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _runs = runs;
        _sorter = sorter;
        _drafter = drafter;
        _model = model;
        _unitOfWorkManager = unitOfWorkManager;
    }

    /// <summary>
    /// Works until it is done or the time is over, and goes on from there the next time. A failure is written down and
    /// not thrown, so that other surveys have their turn.
    /// </summary>
    public async Task AnalyzeAsync(Guid surveyId, Func<bool> isTimeLeft, CancellationToken cancellationToken = default)
    {
        try
        {
            var model = await _model.DescribeAsync(cancellationToken);
            if (await _sorter.SortAsync(surveyId, isTimeLeft, cancellationToken)
                && await _drafter.DraftAsync(surveyId, isTimeLeft, cancellationToken))
            {
                await ChangeAsync(surveyId, run => run.Complete(model.Model, model.PromptVersion, Clock.Now));
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            Logger.LogError(exception, "The written answers of survey {SurveyId} could not be analysed.", surveyId);
            await ChangeAsync(surveyId, run => run.Fail(Clock.Now));
        }
    }

    private async Task ChangeAsync(Guid surveyId, Action<AnalysisRun> change)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true);
        var run = await _runs.GetAsync(surveyId);
        change(run);
        await _runs.UpdateAsync(run);
        await unitOfWork.CompleteAsync();
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Orgyntra.Constants.Insights;
using Orgyntra.DomainServices.Responses;
using Orgyntra.Entities.CommentTopics;
using Orgyntra.Entities.InsightThemes;
using Orgyntra.Entities.SurveyResults;
using Orgyntra.Enums.Insights;
using Orgyntra.Enums.Surveys;
using Orgyntra.Repositories.SurveyComments;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace Orgyntra.DomainServices.Insights;

/// <summary>Has a draft written for each topic and sentiment that enough people wrote about.</summary>
public class ThemeDrafter : DomainService
{
    private const int MaxComments = 40;
    private const int MaxCharacters = 12_000;

    private readonly ISurveyCommentRepository _comments;
    private readonly IRepository<CommentTopic, Guid> _topics;
    private readonly IRepository<InsightTheme, Guid> _themes;
    private readonly IInsightModel _model;
    private readonly IKnownNames _names;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public ThemeDrafter(
        ISurveyCommentRepository comments,
        IRepository<CommentTopic, Guid> topics,
        IRepository<InsightTheme, Guid> themes,
        IInsightModel model,
        IKnownNames names,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _comments = comments;
        _topics = topics;
        _themes = themes;
        _model = model;
        _names = names;
        _unitOfWorkManager = unitOfWorkManager;
    }

    /// <returns>Whether every topic had its turn; false when the time ran out before.</returns>
    public async Task<bool> DraftAsync(Guid surveyId, Func<bool> isTimeLeft, CancellationToken cancellationToken)
    {
        foreach (var subject in await GetSubjectsAsync(surveyId, cancellationToken))
        {
            if (!isTimeLeft())
            {
                return false;
            }

            await DraftOneAsync(surveyId, subject, cancellationToken);
        }

        return true;
    }

    /// <summary>Those without a theme so far: an analysis that was interrupted goes on with the rest.</summary>
    private async Task<List<Subject>> GetSubjectsAsync(Guid surveyId, CancellationToken cancellationToken)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true);
        var comments = (await _comments.GetListAsync(c => c.SurveyId == surveyId, cancellationToken: cancellationToken)).ToDictionary(c => c.Id);
        var done = (await _themes.GetListAsync(t => t.SurveyId == surveyId, cancellationToken: cancellationToken))
            .Select(t => (t.Topic, t.Sentiment)).ToHashSet();
        return (await _topics.GetListAsync(t => t.SurveyId == surveyId, cancellationToken: cancellationToken))
            .Where(t => comments.ContainsKey(t.CommentId))
            .GroupBy(t => (t.Topic, t.Sentiment))
            .Where(g => !done.Contains(g.Key))
            .Select(g => new Subject(g.Key.Topic, g.Key.Sentiment, g.Select(t => comments[t.CommentId]).ToList()))
            .Where(s => ThemeRules.ComeFromEnoughPeople(s.Comments))
            .ToList();
    }

    private async Task DraftOneAsync(Guid surveyId, Subject subject, CancellationToken cancellationToken)
    {
        var chosen = ThemeRules.Choose(subject.Comments, MaxComments, MaxCharacters);
        var draft = await _model.WriteThemeAsync(subject.Topic, subject.Sentiment, chosen.Select(c => c.Text).ToList(), cancellationToken);

        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true);
        if (draft is null || !await IsAcceptableAsync(draft, chosen))
        {
            Logger.LogInformation("No theme for {Topic}, {Sentiment} in survey {SurveyId}.", subject.Topic, subject.Sentiment, surveyId);
            return;
        }

        await _themes.InsertAsync(new InsightTheme(
            GuidGenerator.Create(), CurrentTenant.GetId(), surveyId, subject.Topic, subject.Sentiment,
            draft.Title, draft.Summary, subject.Comments.Count), cancellationToken: cancellationToken);
        await unitOfWork.CompleteAsync(cancellationToken);
    }

    private async Task<bool> IsAcceptableAsync(ThemeDraft draft, IReadOnlyList<SurveyComment> given)
        => draft.Title is { Length: > 0 and <= InsightConstants.ThemeTitleMaxLength }
           && draft.Summary is { Length: > 0 and <= InsightConstants.ThemeSummaryMaxLength }
           && draft.Evidence.All(i => i >= 0 && i < given.Count)
           && ThemeRules.ComeFromEnoughPeople(draft.Evidence.Distinct().Select(i => given[i]))
           && ThemeRules.NamesNobody($"{draft.Title}\n{draft.Summary}", await _names.GetAsync());

    private sealed record Subject(SurveyTopic Topic, Sentiment Sentiment, List<SurveyComment> Comments);
}

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Orgyntra.Entities.CommentTopics;
using Orgyntra.Repositories.SurveyComments;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Uow;

namespace Orgyntra.DomainServices.Insights;

/// <summary>Finds the topics of written answers, one answer at a time, and saves after each.</summary>
public class CommentSorter : DomainService
{
    private readonly ISurveyCommentRepository _comments;
    private readonly IRepository<CommentTopic, Guid> _topics;
    private readonly IInsightModel _model;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public CommentSorter(
        ISurveyCommentRepository comments, IRepository<CommentTopic, Guid> topics, IInsightModel model, IUnitOfWorkManager unitOfWorkManager)
    {
        _comments = comments;
        _topics = topics;
        _model = model;
        _unitOfWorkManager = unitOfWorkManager;
    }

    /// <returns>Whether every answer of the survey is sorted; false when the time ran out before.</returns>
    public async Task<bool> SortAsync(Guid surveyId, Func<bool> isTimeLeft, CancellationToken cancellationToken)
    {
        foreach (var id in await GetUnsortedAsync(surveyId, cancellationToken))
        {
            if (!isTimeLeft())
            {
                return false;
            }

            await SortOneAsync(id, cancellationToken);
        }

        return true;
    }

    private async Task<Guid[]> GetUnsortedAsync(Guid surveyId, CancellationToken cancellationToken)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true);
        return (await _comments.GetListAsync(c => c.SurveyId == surveyId && !c.IsSorted, cancellationToken: cancellationToken))
            .Select(c => c.Id).ToArray();
    }

    private async Task SortOneAsync(Guid id, CancellationToken cancellationToken)
    {
        // No transaction: the model may take a minute, and nothing is written before it has answered.
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
        if (await _comments.FindAsync(id, cancellationToken: cancellationToken) is not { } comment)
        {
            return;
        }

        var mentions = await _model.ClassifyAsync(comment.Text, cancellationToken);
        comment.MarkSorted();
        await _topics.InsertManyAsync(
            mentions.DistinctBy(m => m.Topic).Select(m => new CommentTopic(comment, m.Topic, m.Sentiment)), cancellationToken: cancellationToken);
        await _comments.UpdateAsync(comment, cancellationToken: cancellationToken);
        await unitOfWork.CompleteAsync(cancellationToken);
    }
}

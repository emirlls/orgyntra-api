using System;
using Orgyntra.Entities.SurveyResults;
using Orgyntra.Enums.Insights;
using Orgyntra.Enums.Surveys;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Entities.CommentTopics;

/// <summary>One of the topics that a written answer is about, and how it speaks of it.</summary>
public class CommentTopic : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    public Guid SurveyId { get; private set; }

    public Guid CommentId { get; private set; }

    public SurveyTopic Topic { get; private set; }

    public Sentiment Sentiment { get; private set; }

    protected CommentTopic()
    {
    }

    public CommentTopic(SurveyComment comment, SurveyTopic topic, Sentiment sentiment) : base(Guid.NewGuid())
    {
        TenantId = comment.TenantId;
        SurveyId = comment.SurveyId;
        CommentId = comment.Id;
        Topic = topic;
        Sentiment = sentiment;
    }
}

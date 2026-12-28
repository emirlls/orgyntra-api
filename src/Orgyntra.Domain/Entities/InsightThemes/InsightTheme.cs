using System;
using Orgyntra.Constants.Insights;
using Orgyntra.Enums.Insights;
using Orgyntra.Enums.Surveys;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Entities.InsightThemes;

/// <summary>What several people wrote about one topic, in the model's words until a person has approved or changed them.</summary>
public class InsightTheme : AggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    public Guid SurveyId { get; private set; }

    public SurveyTopic Topic { get; private set; }

    public Sentiment Sentiment { get; private set; }

    public string Title { get; private set; } = default!;

    public string Summary { get; private set; } = default!;

    /// <summary>All comments on the topic with this sentiment, also those the summary leaves out.</summary>
    public int CommentCount { get; private set; }

    public ThemeStatus Status { get; private set; }

    protected InsightTheme()
    {
    }

    public InsightTheme(
        Guid id, Guid tenantId, Guid surveyId, SurveyTopic topic, Sentiment sentiment, string title, string summary, int commentCount)
        : base(id)
    {
        TenantId = tenantId;
        SurveyId = surveyId;
        Topic = topic;
        Sentiment = sentiment;
        CommentCount = commentCount;
        Status = ThemeStatus.Draft;
        Write(title, summary);
    }

    /// <summary>Publishes exactly this text, whatever the draft said. A rejected or published theme can be published again.</summary>
    public void Publish(string title, string summary)
    {
        Write(title, summary);
        Status = ThemeStatus.Published;
    }

    /// <summary>Also takes back a published theme.</summary>
    public void Reject() => Status = ThemeStatus.Rejected;

    private void Write(string title, string summary)
    {
        Title = Check.NotNullOrWhiteSpace(title, nameof(title), InsightConstants.ThemeTitleMaxLength).Trim();
        Summary = Check.NotNullOrWhiteSpace(summary, nameof(summary), InsightConstants.ThemeSummaryMaxLength).Trim();
    }
}

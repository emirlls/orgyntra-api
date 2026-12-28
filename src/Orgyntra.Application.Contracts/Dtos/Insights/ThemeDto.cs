using System;
using Orgyntra.Enums.Insights;
using Orgyntra.Enums.Surveys;

namespace Orgyntra.Dtos.Insights;

public class ThemeDto
{
    public Guid Id { get; set; }

    public SurveyTopic Topic { get; set; }

    public Sentiment Sentiment { get; set; }

    public string Title { get; set; } = default!;

    public string Summary { get; set; } = default!;

    /// <summary>All written answers on the topic with this sentiment.</summary>
    public int CommentCount { get; set; }

    public ThemeStatus Status { get; set; }
}

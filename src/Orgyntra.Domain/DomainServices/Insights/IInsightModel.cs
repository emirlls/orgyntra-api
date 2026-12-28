using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Orgyntra.Enums.Insights;
using Orgyntra.Enums.Surveys;

namespace Orgyntra.DomainServices.Insights;

/// <summary>The language model. It is given texts only: no company, survey, department or stored id.</summary>
public interface IInsightModel
{
    Task<ModelDescription> DescribeAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TopicMention>> ClassifyAsync(string comment, CancellationToken cancellationToken = default);

    /// <returns>Nothing when the model found no theme that keeps the rules.</returns>
    Task<ThemeDraft?> WriteThemeAsync(
        SurveyTopic topic, Sentiment sentiment, IReadOnlyList<string> comments, CancellationToken cancellationToken = default);
}

using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Orgyntra.DomainServices.Insights;
using Orgyntra.Enums.Insights;
using Orgyntra.Enums.Surveys;

namespace Orgyntra.Infrastructure;

/// <summary>Finds a topic by word and sums up in one fixed sentence.</summary>
public class TestInsightModel : IInsightModel
{
    public bool IsDown { get; set; }

    public string Summary { get; set; } = "Çalışanlar toplantıların odaklanmayı zorlaştırdığını belirtiyor.";

    public List<string> Classified { get; } = [];

    public Task<ModelDescription> DescribeAsync(CancellationToken cancellationToken = default)
        => IsDown ? throw new HttpRequestException("down") : Task.FromResult(new ModelDescription("test-model", "test-1"));

    public Task<IReadOnlyList<TopicMention>> ClassifyAsync(string comment, CancellationToken cancellationToken = default)
    {
        Classified.Add(comment);
        IReadOnlyList<TopicMention> mentions = comment.Contains("oplantı") ? [new TopicMention(SurveyTopic.Workload, Sentiment.Negative)] : [];
        return Task.FromResult(mentions);
    }

    public Task<ThemeDraft?> WriteThemeAsync(
        SurveyTopic topic, Sentiment sentiment, IReadOnlyList<string> comments, CancellationToken cancellationToken = default)
        => Task.FromResult<ThemeDraft?>(new ThemeDraft("Toplantı yoğunluğu", Summary, Enumerable.Range(0, comments.Count).ToList()));
}

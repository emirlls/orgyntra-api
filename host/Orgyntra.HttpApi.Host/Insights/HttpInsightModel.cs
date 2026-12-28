using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Orgyntra.DomainServices.Insights;
using Orgyntra.Enums.Insights;
using Orgyntra.Enums.Surveys;

namespace Orgyntra.Insights;

/// <summary>Asks the AI service. Comments are numbered anew in each request, so it never sees an id of the database.</summary>
public class HttpInsightModel(HttpClient client) : IInsightModel
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public async Task<ModelDescription> DescribeAsync(CancellationToken cancellationToken = default)
        => await client.GetFromJsonAsync<ModelDescription>("v1/about", Json, cancellationToken) ?? throw Empty();

    public async Task<IReadOnlyList<TopicMention>> ClassifyAsync(string comment, CancellationToken cancellationToken = default)
        => (await PostAsync<Classification>("v1/classifications", new { text = comment }, cancellationToken)).Topics;

    public async Task<ThemeDraft?> WriteThemeAsync(
        SurveyTopic topic, Sentiment sentiment, IReadOnlyList<string> comments, CancellationToken cancellationToken = default)
    {
        var numbered = comments.Select((text, index) => new { id = $"c{index + 1}", text }).ToList();
        var theme = (await PostAsync<ThemeAnswer>("v1/themes", new { topic, sentiment, comments = numbered }, cancellationToken)).Theme;
        return theme is null
            ? null
            : new ThemeDraft(theme.Title, theme.Summary, theme.CommentIds.Select(id => numbered.FindIndex(c => c.id == id)).ToList());
    }

    private async Task<T> PostAsync<T>(string path, object body, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(path, body, Json, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(Json, cancellationToken) ?? throw Empty();
    }

    private static HttpRequestException Empty() => new("The AI service gave an empty answer.");

    private sealed record Classification(List<TopicMention> Topics);

    private sealed record ThemeAnswer(ThemeText? Theme);

    private sealed record ThemeText(string Title, string Summary, List<string> CommentIds);
}

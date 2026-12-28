using System.Collections.Generic;
using System.Linq;
using Orgyntra.Dtos.Insights;
using Orgyntra.Entities.InsightThemes;

namespace Orgyntra.Services.Insights;

internal static class ThemeDtos
{
    /// <summary>What most people wrote about first.</summary>
    public static List<ThemeDto> From(IEnumerable<InsightTheme> themes)
        => themes.OrderByDescending(t => t.CommentCount).ThenBy(t => t.Topic).ThenBy(t => t.Sentiment).Select(t => new ThemeDto
        {
            Id = t.Id,
            Topic = t.Topic,
            Sentiment = t.Sentiment,
            Title = t.Title,
            Summary = t.Summary,
            CommentCount = t.CommentCount,
            Status = t.Status
        }).ToList();
}

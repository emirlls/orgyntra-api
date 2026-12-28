using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Orgyntra.Constants.Insights;
using Orgyntra.DomainServices.Responses;
using Orgyntra.Entities.SurveyResults;

namespace Orgyntra.DomainServices.Insights;

public static partial class ThemeRules
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>
    /// Answers of one person are not tied together, so three comments may be one person's answers to three questions.
    /// Three on the same question are three people.
    /// </summary>
    public static bool ComeFromEnoughPeople(IEnumerable<SurveyComment> comments)
        => comments.GroupBy(c => c.QuestionId).Any(g => g.Count() >= InsightConstants.MinPeople);

    /// <summary>Whether a text of the model names nobody and gives no contact details.</summary>
    public static bool NamesNobody(string text, IEnumerable<string> names)
    {
        // A capital letter counts as the sign of a name, but at the start of a sentence every word has one.
        var plain = SentenceStart().Replace(text, m => m.Value.ToLower(Turkish));
        return Redactor.Redact(plain, names) == plain.Normalize();
    }

    /// <summary>
    /// As many as the model can read at once. First enough on one question, so that a theme stays possible, and
    /// the rest in the order of their random ids.
    /// </summary>
    public static List<SurveyComment> Choose(IReadOnlyCollection<SurveyComment> comments, int maxCount, int maxCharacters)
    {
        var first = comments.GroupBy(c => c.QuestionId).MaxBy(g => g.Count())!.OrderBy(c => c.Id).Take(InsightConstants.MinPeople).ToList();
        var length = 0;
        return first.Concat(comments.Except(first).OrderBy(c => c.Id)).Take(maxCount)
            .TakeWhile(c => (length += c.Text.Length) <= maxCharacters).ToList();
    }

    [GeneratedRegex(@"(?:^|[.!?\n]\s*)\p{Lu}")]
    private static partial Regex SentenceStart();
}

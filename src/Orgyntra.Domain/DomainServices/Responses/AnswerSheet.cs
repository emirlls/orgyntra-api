using System;
using System.Collections.Generic;
using System.Linq;
using Orgyntra.Constants;
using Orgyntra.Constants.Surveys;
using Orgyntra.Entities.PendingResponses;
using Orgyntra.Entities.Surveys;
using Orgyntra.Enums.Surveys;
using Volo.Abp;

namespace Orgyntra.DomainServices.Responses;

public static class AnswerSheet
{
    /// <summary>Checks the answers against the questions and leaves out empty ones.</summary>
    public static List<GivenAnswer> Check(Survey survey, IReadOnlyCollection<GivenAnswer> answers)
    {
        var byQuestion = answers.GroupBy(a => a.QuestionId).ToDictionary(g => g.Key, g => g.ToList());
        var result = new List<GivenAnswer>();
        foreach (var question in survey.Questions)
        {
            byQuestion.Remove(question.Id, out var given);
            var answer = given is null ? null : given.Count == 1 ? Read(question, given[0]) : throw Invalid();
            if (answer is not null)
            {
                result.Add(answer);
            }
            else if (question.IsRequired)
            {
                throw Invalid();
            }
        }

        // Something left over belongs to another survey.
        return result.Count > 0 && byQuestion.Count == 0 ? result : throw Invalid();
    }

    private static GivenAnswer? Read(SurveyQuestion question, GivenAnswer given)
    {
        var text = string.IsNullOrWhiteSpace(given.Text) ? null : given.Text.Trim();
        var isEmpty = given.Number is null && given.OptionIds.Count == 0 && text is null;
        if (isEmpty)
        {
            return null;
        }

        var fits = question.Kind switch
        {
            QuestionKind.Scale => given is { Number: >= 1 and <= 5, OptionIds.Count: 0 } && text is null,
            QuestionKind.YesNo => given is { Number: >= 1 and <= 3, OptionIds.Count: 0 } && text is null,
            QuestionKind.SingleChoice => given is { Number: null, OptionIds.Count: 1 } && text is null && AreOptions(),
            QuestionKind.MultipleChoice => given.Number is null && text is null && AreOptions(),
            QuestionKind.Text => given is { Number: null, OptionIds.Count: 0 } && text?.Length <= SurveyConstants.AnswerMaxLength,
            _ => false
        };
        return fits ? given with { Text = text } : throw Invalid();

        bool AreOptions() => given.OptionIds.Distinct().Count() == given.OptionIds.Count
                             && given.OptionIds.All(id => question.Options.Any(o => o.Id == id));
    }

    private static BusinessException Invalid() => new(ErrorCodes.AnswersInvalid);
}

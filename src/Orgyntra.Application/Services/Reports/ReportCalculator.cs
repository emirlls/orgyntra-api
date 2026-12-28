using System;
using System.Collections.Generic;
using System.Linq;
using Orgyntra.DomainServices.Responses;
using Orgyntra.Dtos.Reports;
using Orgyntra.Entities.SurveyResults;
using Orgyntra.Entities.Surveys;
using Orgyntra.Enums.Surveys;

namespace Orgyntra.Services.Reports;

/// <summary>Turns the counts of a closed survey into its report.</summary>
public static class ReportCalculator
{
    public static ReportDto Calculate(Survey survey, IReadOnlyCollection<SurveyResultGroup> groups, IReadOnlyCollection<SurveyTally> tallies)
    {
        var questions = survey.Questions.OrderBy(q => q.Order).ToList();
        var byQuestion = tallies.ToLookup(t => t.QuestionId);
        var responseCount = survey.ResponseCount ?? 0;
        return new ReportDto
        {
            Id = survey.Id,
            Title = survey.Title,
            EndsAt = survey.EndsAt!.Value,
            InvitedCount = survey.InvitedCount ?? 0,
            ResponseCount = responseCount,
            IsParticipationLow = responseCount is > 0 and < DepartmentGroups.Smallest,
            Topics = Topics(questions)
                .Select(topic => (topic.Key, Scores: new Scores(topic.SelectMany(q => byQuestion[q.Id]))))
                .Where(x => x.Scores.Total > 0)
                .Select(x => new TopicResultDto
                {
                    Topic = x.Key,
                    Average = x.Scores.Average,
                    Negative = x.Scores.Between(1, 2),
                    Neutral = x.Scores.Between(3, 3),
                    Positive = x.Scores.Between(4, 5)
                }).ToList(),
            Questions = questions.Select(q => ToResult(q, byQuestion[q.Id].ToList())).ToList(),
            Departments = BreakDown(questions, groups, tallies)
        };
    }

    private static IEnumerable<IGrouping<SurveyTopic, SurveyQuestion>> Topics(IEnumerable<SurveyQuestion> questions)
        => questions.Where(q => q is { Kind: QuestionKind.Scale, Topic: not null }).GroupBy(q => q.Topic!.Value);

    private static QuestionResultDto ToResult(SurveyQuestion question, IReadOnlyCollection<SurveyTally> tallies)
    {
        var scores = new Scores(tallies);
        return new QuestionResultDto
        {
            Id = question.Id,
            Kind = question.Kind,
            Topic = question.Topic,
            Text = question.Text,
            AnswerCount = tallies.Where(t => t.Number is null && t.OptionId is null).Sum(t => t.Count),
            Average = question.Kind == QuestionKind.Scale && scores.Total > 0 ? scores.Average : null,
            Answers = question.Kind switch
            {
                QuestionKind.Scale => Numbers(5),
                QuestionKind.YesNo => Numbers(3),
                _ => question.Options.OrderBy(o => o.Order)
                    .Select(o => new AnswerCountDto { Option = o.Text, Count = tallies.Where(t => t.OptionId == o.Id).Sum(t => t.Count) }).ToList()
            }
        };

        List<AnswerCountDto> Numbers(int last)
            => Enumerable.Range(1, last).Select(n => new AnswerCountDto { Number = n, Count = scores.Between(n, n) }).ToList();
    }

    /// <summary>
    /// The groups are large, but few people in one of them may have answered an optional question. Such a topic is left
    /// out for every group: with the others shown, the small one could be worked out from the whole company's result.
    /// </summary>
    private static DepartmentBreakdownDto? BreakDown(
        IReadOnlyCollection<SurveyQuestion> questions, IReadOnlyCollection<SurveyResultGroup> groups, IReadOnlyCollection<SurveyTally> tallies)
    {
        if (groups.Count < 2 || groups.Any(g => g.ResponseCount < DepartmentGroups.Smallest))
        {
            return null;
        }

        var ordered = groups.OrderBy(g => g.Department is null).ThenBy(g => g.Department, StringComparer.CurrentCultureIgnoreCase).ToList();
        var byPlace = tallies.ToLookup(t => (t.GroupId, t.QuestionId));
        var topics = Topics(questions)
            .Where(topic => topic.All(q => ordered.All(g => new Scores(byPlace[(g.Id, q.Id)]).Total >= DepartmentGroups.Smallest)))
            .Select(topic => new TopicByDepartmentDto
            {
                Topic = topic.Key,
                Averages = ordered.Select(g => new Scores(topic.SelectMany(q => byPlace[(g.Id, q.Id)])).Average).ToList()
            }).ToList();

        return topics.Count == 0 ? null : new DepartmentBreakdownDto
        {
            Groups = ordered.Select(g => new DepartmentGroupDto { Name = g.Department, ResponseCount = g.ResponseCount }).ToList(),
            Topics = topics
        };
    }

    /// <summary>How often each number was given.</summary>
    private sealed class Scores(IEnumerable<SurveyTally> tallies)
    {
        private readonly List<SurveyTally> _numbers = tallies.Where(t => t.Number is not null).ToList();

        public int Total => _numbers.Sum(t => t.Count);

        public decimal Average => Math.Round((decimal)_numbers.Sum(t => t.Number!.Value * t.Count) / Total, 2, MidpointRounding.AwayFromZero);

        public int Between(int from, int to) => _numbers.Where(t => t.Number >= from && t.Number <= to).Sum(t => t.Count);
    }
}

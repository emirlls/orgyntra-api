using System;
using System.Collections.Generic;
using System.Linq;
using Orgyntra.Dtos.Reports;
using Orgyntra.Entities.SurveyResults;
using Orgyntra.Entities.Surveys;
using Orgyntra.Enums.Surveys;
using Shouldly;
using Xunit;

namespace Orgyntra.Services.Reports;

public class ReportCalculatorTests
{
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 12, 28, 9, 0, 0, DateTimeKind.Utc);

    private readonly List<SurveyResultGroup> _groups = [];
    private readonly List<SurveyTally> _tallies = [];

    private static Survey Close(int responses, params NewQuestion[] questions)
    {
        var survey = new Survey(Guid.NewGuid(), Company, "Nabız", Now);
        survey.Describe("Nabız", null, Now.AddDays(1));
        survey.SetQuestions(questions, Guid.NewGuid);
        survey.Publish(Now);
        survey.Close(20, responses, Now.AddDays(2));
        return survey;
    }

    private static NewQuestion Scale(SurveyTopic? topic) => new(QuestionKind.Scale, topic, "Soru", false, []);

    private SurveyResultGroup Group(Survey survey, string? department, int responses)
    {
        var group = new SurveyResultGroup(Company, survey.Id, department, responses);
        _groups.Add(group);
        return group;
    }

    /// <summary>One score per person.</summary>
    private void Score(SurveyResultGroup group, SurveyQuestion question, params int[] scores)
    {
        _tallies.AddRange(scores.GroupBy(s => s).Select(s => new SurveyTally(Company, group.Id, question.Id, s.Key, null, s.Count())));
        _tallies.Add(new SurveyTally(Company, group.Id, question.Id, null, null, scores.Length));
    }

    private ReportDto Report(Survey survey) => ReportCalculator.Calculate(survey, _groups, _tallies);

    [Fact]
    public void A_topic_puts_its_questions_and_all_groups_together()
    {
        var survey = Close(10, Scale(SurveyTopic.Career), Scale(SurveyTopic.Career), Scale(null));
        var (sales, others) = (Group(survey, "Satış", 5), Group(survey, null, 5));
        Score(sales, survey.Questions[0], 1, 2, 3, 4, 5);
        Score(others, survey.Questions[0], 5, 5, 5, 5, 5);
        Score(sales, survey.Questions[1], 3);
        Score(sales, survey.Questions[2], 1);

        var report = Report(survey);

        var topic = report.Topics.ShouldHaveSingleItem();
        (topic.Topic, topic.Average, topic.Negative, topic.Neutral, topic.Positive).ShouldBe((SurveyTopic.Career, 3.91m, 2, 2, 7));
        report.Questions[0].Average.ShouldBe(4m);
        report.Questions[0].AnswerCount.ShouldBe(10);
        report.Questions[0].Answers.Select(a => a.Count).ShouldBe([1, 1, 1, 1, 6]);
        report.IsParticipationLow.ShouldBeFalse();
    }

    [Fact]
    public void Departments_are_compared_only_where_every_group_has_enough_answers()
    {
        var survey = Close(11, Scale(SurveyTopic.Career), Scale(SurveyTopic.Tools));
        var (others, sales) = (Group(survey, null, 5), Group(survey, "Satış", 6));
        Score(others, survey.Questions[0], 1, 1, 1, 1, 2);
        Score(sales, survey.Questions[0], 4, 4, 4, 4, 4, 4);
        // Only one of the others answered the second question.
        Score(others, survey.Questions[1], 1);
        Score(sales, survey.Questions[1], 5, 5, 5, 5, 5, 5);

        var report = Report(survey);

        report.Topics.Count.ShouldBe(2);
        report.Departments!.Groups.Select(g => (g.Name, g.ResponseCount)).ShouldBe([("Satış", 6), (null, 5)]);
        var topic = report.Departments.Topics.ShouldHaveSingleItem();
        topic.Topic.ShouldBe(SurveyTopic.Career);
        topic.Averages.ShouldBe([4m, 1.2m]);
    }

    [Fact]
    public void One_group_is_no_breakdown_and_few_answers_are_pointed_out()
    {
        var survey = Close(4, Scale(SurveyTopic.Career));
        Score(Group(survey, null, 4), survey.Questions[0], 1, 1, 1, 1);

        var report = Report(survey);

        report.Departments.ShouldBeNull();
        report.IsParticipationLow.ShouldBeTrue();
        report.Topics.ShouldHaveSingleItem().Average.ShouldBe(1m);
    }

    [Fact]
    public void A_survey_without_responses_has_a_report_too()
    {
        var report = Report(Close(0, Scale(SurveyTopic.Career), new NewQuestion(QuestionKind.YesNo, null, "Soru", true, [])));

        report.Topics.ShouldBeEmpty();
        report.IsParticipationLow.ShouldBeFalse();
        report.Questions.ShouldAllBe(q => q.AnswerCount == 0 && q.Average == null);
        report.Questions[1].Answers.Select(a => a.Number).ShouldBe([1, 2, 3]);
    }
}

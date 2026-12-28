using System;
using System.Collections.Generic;
using Orgyntra.Enums.Surveys;

namespace Orgyntra.Dtos.Reports;

public class QuestionResultDto
{
    public Guid Id { get; set; }

    public QuestionKind Kind { get; set; }

    public SurveyTopic? Topic { get; set; }

    public string Text { get; set; } = default!;

    public int AnswerCount { get; set; }

    /// <summary>Of a scale question that was answered.</summary>
    public decimal? Average { get; set; }

    /// <summary>Every possible answer, also those nobody gave. Empty for written answers, which are never shown.</summary>
    public List<AnswerCountDto> Answers { get; set; } = [];
}

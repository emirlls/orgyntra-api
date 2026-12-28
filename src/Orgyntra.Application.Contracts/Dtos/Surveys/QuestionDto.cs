using System;
using System.Collections.Generic;
using Orgyntra.Enums.Surveys;

namespace Orgyntra.Dtos.Surveys;

public class QuestionDto
{
    public Guid Id { get; set; }

    public QuestionKind Kind { get; set; }

    public SurveyTopic? Topic { get; set; }

    public string Text { get; set; } = default!;

    public bool IsRequired { get; set; }

    public List<OptionDto> Options { get; set; } = [];
}

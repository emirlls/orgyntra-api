using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Orgyntra.Constants.Surveys;

namespace Orgyntra.Dtos.Surveys;

public class AnswerDto
{
    public Guid QuestionId { get; set; }

    /// <summary>1 to 5 on a scale; 1 yes, 2 no, 3 not sure.</summary>
    public int? Number { get; set; }

    [MaxLength(SurveyConstants.MaxOptions)]
    public List<Guid> OptionIds { get; set; } = [];

    [StringLength(SurveyConstants.AnswerMaxLength)]
    public string? Text { get; set; }
}

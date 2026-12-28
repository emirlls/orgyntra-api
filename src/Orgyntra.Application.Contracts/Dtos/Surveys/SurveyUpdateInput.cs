using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Orgyntra.Constants.Surveys;

namespace Orgyntra.Dtos.Surveys;

public class SurveyUpdateInput
{
    [Required]
    [StringLength(SurveyConstants.TitleMaxLength)]
    public string Title { get; set; } = default!;

    [StringLength(SurveyConstants.DescriptionMaxLength)]
    public string? Description { get; set; }

    public DateTime? EndsAt { get; set; }

    [MaxLength(SurveyConstants.MaxQuestions)]
    public List<QuestionInput> Questions { get; set; } = [];

    [Required]
    public string ConcurrencyStamp { get; set; } = default!;
}

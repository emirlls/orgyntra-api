using System.ComponentModel.DataAnnotations;
using Orgyntra.Constants.Surveys;

namespace Orgyntra.Dtos.Surveys;

public class SurveyCreateInput
{
    [Required]
    [StringLength(SurveyConstants.TitleMaxLength)]
    public string Title { get; set; } = default!;

    /// <summary>Starts with the ready-made question set instead of an empty one.</summary>
    public bool UseTemplate { get; set; }
}

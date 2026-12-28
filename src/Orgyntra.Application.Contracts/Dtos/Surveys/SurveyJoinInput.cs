using System.ComponentModel.DataAnnotations;

namespace Orgyntra.Dtos.Surveys;

public class SurveyJoinInput
{
    [Required]
    [StringLength(128)]
    public string Code { get; set; } = default!;
}

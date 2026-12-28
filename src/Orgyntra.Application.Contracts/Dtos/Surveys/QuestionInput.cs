using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Orgyntra.Constants.Surveys;
using Orgyntra.Enums.Surveys;

namespace Orgyntra.Dtos.Surveys;

public class QuestionInput
{
    [EnumDataType(typeof(QuestionKind))]
    public QuestionKind Kind { get; set; }

    [EnumDataType(typeof(SurveyTopic))]
    public SurveyTopic? Topic { get; set; }

    [Required]
    [StringLength(SurveyConstants.QuestionMaxLength)]
    public string Text { get; set; } = default!;

    public bool IsRequired { get; set; }

    [MaxLength(SurveyConstants.MaxOptions)]
    public List<string> Options { get; set; } = [];
}

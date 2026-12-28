using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Orgyntra.Constants.Surveys;

namespace Orgyntra.Dtos.Surveys;

public class AnswersInput
{
    [MaxLength(SurveyConstants.MaxQuestions)]
    public List<AnswerDto> Answers { get; set; } = [];
}

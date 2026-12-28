using System.Collections.Generic;

namespace Orgyntra.Dtos.Surveys;

public class MySurveyDetailsDto : MySurveyDto
{
    public List<QuestionDto> Questions { get; set; } = [];

    /// <summary>The member's own, as they were stored; empty before the first time.</summary>
    public List<AnswerDto> Answers { get; set; } = [];
}

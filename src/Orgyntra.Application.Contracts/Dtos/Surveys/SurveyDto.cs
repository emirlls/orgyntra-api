using System.Collections.Generic;

namespace Orgyntra.Dtos.Surveys;

public class SurveyDto : SurveyListItemDto
{
    public string? Description { get; set; }

    public List<QuestionDto> Questions { get; set; } = [];

    /// <summary>Sent back when saving, so two people do not overwrite each other.</summary>
    public string ConcurrencyStamp { get; set; } = default!;
}

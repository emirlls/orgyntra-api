using System;
using Orgyntra.Enums.Surveys;

namespace Orgyntra.Dtos.Surveys;

public class SurveyListItemDto
{
    public Guid Id { get; set; }

    public string Title { get; set; } = default!;

    public SurveyStatus Status { get; set; }

    public DateTime? EndsAt { get; set; }
}

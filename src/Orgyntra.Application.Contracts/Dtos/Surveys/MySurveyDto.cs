using System;

namespace Orgyntra.Dtos.Surveys;

public class MySurveyDto
{
    public Guid Id { get; set; }

    public string Title { get; set; } = default!;

    public string? Description { get; set; }

    public DateTime EndsAt { get; set; }

    public bool HasAnswered { get; set; }
}

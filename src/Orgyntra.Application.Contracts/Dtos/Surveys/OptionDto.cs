using System;

namespace Orgyntra.Dtos.Surveys;

public class OptionDto
{
    public Guid Id { get; set; }

    public string Text { get; set; } = default!;
}

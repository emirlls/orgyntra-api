namespace Orgyntra.Dtos.Reports;

public class AnswerCountDto
{
    /// <summary>1 to 5 on a scale; 1 yes, 2 no, 3 not sure.</summary>
    public int? Number { get; set; }

    /// <summary>Text of the option, for a choice.</summary>
    public string? Option { get; set; }

    public int Count { get; set; }
}

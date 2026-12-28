using Orgyntra.Enums.Surveys;

namespace Orgyntra.Dtos.Reports;

public class TopicResultDto
{
    public SurveyTopic Topic { get; set; }

    public decimal Average { get; set; }

    /// <summary>Answers of 1 and 2.</summary>
    public int Negative { get; set; }

    public int Neutral { get; set; }

    /// <summary>Answers of 4 and 5.</summary>
    public int Positive { get; set; }
}

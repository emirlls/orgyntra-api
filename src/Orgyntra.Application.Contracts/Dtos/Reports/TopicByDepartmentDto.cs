using System.Collections.Generic;
using Orgyntra.Enums.Surveys;

namespace Orgyntra.Dtos.Reports;

public class TopicByDepartmentDto
{
    public SurveyTopic Topic { get; set; }

    /// <summary>In the order of the groups.</summary>
    public List<decimal> Averages { get; set; } = [];
}

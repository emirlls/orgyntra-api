using System.Collections.Generic;

namespace Orgyntra.Dtos.Reports;

public class ReportDto : ReportListItemDto
{
    /// <summary>So few answered that the results may give people away.</summary>
    public bool IsParticipationLow { get; set; }

    /// <summary>Scale questions by topic, in the order of the survey.</summary>
    public List<TopicResultDto> Topics { get; set; } = [];

    public List<QuestionResultDto> Questions { get; set; } = [];

    /// <summary>Nothing when it would show only one group or only small ones.</summary>
    public DepartmentBreakdownDto? Departments { get; set; }
}

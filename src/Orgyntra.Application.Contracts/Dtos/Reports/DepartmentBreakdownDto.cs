using System.Collections.Generic;

namespace Orgyntra.Dtos.Reports;

public class DepartmentBreakdownDto
{
    public List<DepartmentGroupDto> Groups { get; set; } = [];

    public List<TopicByDepartmentDto> Topics { get; set; } = [];
}

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Orgyntra.Surveys;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Orgyntra.Reports;

public class ReportListItemDto
{
    public Guid Id { get; set; }

    public string Title { get; set; } = default!;

    public DateTime EndsAt { get; set; }

    public int InvitedCount { get; set; }

    /// <summary>Can be more than were invited in the end: answers of someone uninvited later still count.</summary>
    public int ResponseCount { get; set; }
}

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

public class QuestionResultDto
{
    public Guid Id { get; set; }

    public QuestionKind Kind { get; set; }

    public SurveyTopic? Topic { get; set; }

    public string Text { get; set; } = default!;

    public int AnswerCount { get; set; }

    /// <summary>Of a scale question that was answered.</summary>
    public decimal? Average { get; set; }

    /// <summary>Every possible answer, also those nobody gave. Empty for written answers, which are never shown.</summary>
    public List<AnswerCountDto> Answers { get; set; } = [];
}

public class AnswerCountDto
{
    /// <summary>1 to 5 on a scale; 1 yes, 2 no, 3 not sure.</summary>
    public int? Number { get; set; }

    /// <summary>Text of the option, for a choice.</summary>
    public string? Option { get; set; }

    public int Count { get; set; }
}

public class DepartmentBreakdownDto
{
    public List<DepartmentGroupDto> Groups { get; set; } = [];

    public List<TopicByDepartmentDto> Topics { get; set; } = [];
}

public class DepartmentGroupDto
{
    /// <summary>Nothing for the departments that are counted together.</summary>
    public string? Name { get; set; }

    public int ResponseCount { get; set; }
}

public class TopicByDepartmentDto
{
    public SurveyTopic Topic { get; set; }

    /// <summary>In the order of the groups.</summary>
    public List<decimal> Averages { get; set; } = [];
}

/// <summary>Results of closed surveys. Before the end there are none, for anybody.</summary>
public interface IReportAppService : IApplicationService
{
    /// <summary>The latest first.</summary>
    Task<PagedResultDto<ReportListItemDto>> GetListAsync(PagedResultRequestDto input);

    Task<ReportDto> GetAsync(Guid id);
}

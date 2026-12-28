using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Responses;

/// <summary>Those who answered a closed survey, by department; small departments are together in one group.</summary>
public class SurveyResultGroup : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    public Guid SurveyId { get; private set; }

    /// <summary>Its name when the survey closed. Nothing for those counted together.</summary>
    public string? Department { get; private set; }

    public int ResponseCount { get; private set; }

    protected SurveyResultGroup()
    {
    }

    public SurveyResultGroup(Guid tenantId, Guid surveyId, string? department, int responseCount) : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        SurveyId = surveyId;
        Department = department;
        ResponseCount = responseCount;
    }
}

/// <summary>
/// How many in a group gave one answer. Only counts are kept: no row stands for a person, so answers to different
/// questions cannot be put together again.
/// </summary>
public class SurveyTally : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    public Guid GroupId { get; private set; }

    public Guid QuestionId { get; private set; }

    /// <summary>With neither a number nor an option, the count is of all who answered the question.</summary>
    public int? Number { get; private set; }

    public Guid? OptionId { get; private set; }

    public int Count { get; private set; }

    protected SurveyTally()
    {
    }

    public SurveyTally(Guid tenantId, Guid groupId, Guid questionId, int? number, Guid? optionId, int count) : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        GroupId = groupId;
        QuestionId = questionId;
        Number = number;
        OptionId = optionId;
        Count = count;
    }
}

/// <summary>A written answer, apart from its writer's department and other answers.</summary>
public class SurveyComment : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    public Guid SurveyId { get; private set; }

    public Guid QuestionId { get; private set; }

    public string Text { get; private set; } = default!;

    protected SurveyComment()
    {
    }

    public SurveyComment(Guid tenantId, Guid surveyId, Guid questionId, string text) : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        SurveyId = surveyId;
        QuestionId = questionId;
        Text = text;
    }
}

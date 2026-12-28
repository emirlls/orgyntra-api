using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Entities.SurveyResults;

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

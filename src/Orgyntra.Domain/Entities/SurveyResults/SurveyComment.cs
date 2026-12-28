using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Entities.SurveyResults;

/// <summary>A written answer, apart from its writer's department and other answers.</summary>
public class SurveyComment : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    public Guid SurveyId { get; private set; }

    public Guid QuestionId { get; private set; }

    public string Text { get; private set; } = default!;

    /// <summary>Its topics have been looked for; there may be none.</summary>
    public bool IsSorted { get; private set; }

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

    public void MarkSorted() => IsSorted = true;
}

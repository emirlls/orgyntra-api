using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Entities.SurveyResults;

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

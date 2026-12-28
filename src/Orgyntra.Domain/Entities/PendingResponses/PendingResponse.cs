using System;
using System.Collections.Generic;
using System.Text.Json;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Entities.PendingResponses;

/// <summary>
/// What someone answered, as long as the survey is open and it can be changed. No account, address or time, and a
/// random id: sequential ids would tell the order in which people came.
/// </summary>
public class PendingResponse : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    public Guid SurveyId { get; private set; }

    /// <summary>Unique in the survey, so nobody has two responses.</summary>
    public string Pseudonym { get; private set; } = default!;

    public Guid? DepartmentId { get; private set; }

    /// <summary>All answers in one value: two updates at once leave one of the two whole, never a mixture.</summary>
    public string AnswersJson { get; private set; } = default!;

    protected PendingResponse()
    {
    }

    public PendingResponse(Guid tenantId, Guid surveyId, string pseudonym) : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        SurveyId = surveyId;
        Pseudonym = pseudonym;
    }

    public void Answer(IReadOnlyList<GivenAnswer> answers, Guid? departmentId)
    {
        AnswersJson = JsonSerializer.Serialize(answers);
        DepartmentId = departmentId;
    }

    public List<GivenAnswer> GetAnswers() => JsonSerializer.Deserialize<List<GivenAnswer>>(AnswersJson)!;
}

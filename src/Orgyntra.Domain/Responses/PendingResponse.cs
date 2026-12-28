using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Responses;

/// <param name="Number">1 to 5 on a scale; 1 yes, 2 no, 3 not sure.</param>
public sealed record GivenAnswer(Guid QuestionId, int? Number, IReadOnlyList<Guid> OptionIds, string? Text);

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

public interface IPendingResponseRepository : IRepository<PendingResponse, Guid>
{
    /// <summary>Deleted rows stay in the database's files for a while; this clears those that tied answers to people.</summary>
    Task PurgeDeletedAsync(CancellationToken cancellationToken = default);
}

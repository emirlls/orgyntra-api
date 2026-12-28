using System;
using Orgyntra.Constants;
using Orgyntra.Enums.Insights;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Entities.AnalysisRuns;

/// <summary>The analysis of a closed survey's written answers; its id is the survey's.</summary>
public class AnalysisRun : AggregateRoot<Guid>, IMultiTenant
{
    /// <summary>How long to wait after each failure. The failure after the last pause is final.</summary>
    private static readonly TimeSpan[] Pauses = [TimeSpan.FromMinutes(10), TimeSpan.FromHours(1)];

    public Guid? TenantId { get; private set; }

    public AnalysisStatus Status { get; private set; }

    public int FailedAttempts { get; private set; }

    public DateTime NextAttemptAt { get; private set; }

    public DateTime? FinishedAt { get; private set; }

    public string? Model { get; private set; }

    public string? PromptVersion { get; private set; }

    protected AnalysisRun()
    {
    }

    public AnalysisRun(Guid surveyId, Guid tenantId, DateTime now) : base(surveyId)
    {
        TenantId = tenantId;
        Status = AnalysisStatus.Waiting;
        NextAttemptAt = now;
    }

    public void Complete(string model, string promptVersion, DateTime now)
    {
        Require(AnalysisStatus.Waiting);
        Status = AnalysisStatus.Completed;
        Model = model;
        PromptVersion = promptVersion;
        FinishedAt = now;
    }

    public void Fail(DateTime now)
    {
        Require(AnalysisStatus.Waiting);
        if (FailedAttempts < Pauses.Length)
        {
            NextAttemptAt = now + Pauses[FailedAttempts];
        }
        else
        {
            Status = AnalysisStatus.Failed;
        }

        FailedAttempts++;
    }

    /// <summary>Goes on where it stopped: comments that were sorted are not sorted again.</summary>
    public void Restart(DateTime now)
    {
        Require(AnalysisStatus.Failed);
        Status = AnalysisStatus.Waiting;
        FailedAttempts = 0;
        NextAttemptAt = now;
    }

    private void Require(AnalysisStatus status)
    {
        if (Status != status)
        {
            throw new BusinessException(ErrorCodes.AnalysisWrongStatus);
        }
    }
}

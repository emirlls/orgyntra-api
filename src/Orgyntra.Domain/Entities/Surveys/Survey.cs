using System;
using System.Collections.Generic;
using System.Linq;
using Orgyntra.Common;
using Orgyntra.Constants;
using Orgyntra.Constants.Surveys;
using Orgyntra.Enums.Surveys;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Entities.Surveys;

/// <summary>Draft, then published, then closed; never back. Its questions are fixed from the moment it is published.</summary>
public class Survey : AggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    public string Title { get; private set; } = default!;

    public string? Description { get; private set; }

    public SurveyStatus Status { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? EndsAt { get; private set; }

    /// <summary>
    /// Part of the invite link. It lets in only signed-in members of the company, so it is kept readable and the link
    /// can be copied again.
    /// </summary>
    public string? InviteCode { get; private set; }

    /// <summary>How many were invited when it closed.</summary>
    public int? InvitedCount { get; private set; }

    /// <summary>How many had answered when it closed.</summary>
    public int? ResponseCount { get; private set; }

    public List<SurveyQuestion> Questions { get; private set; } = [];

    protected Survey()
    {
    }

    public Survey(Guid id, Guid tenantId, string title, DateTime now) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        Status = SurveyStatus.Draft;
        CreatedAt = now;
        SetTitle(title);
    }

    public bool IsOpen(DateTime now) => Status == SurveyStatus.Published && now < EndsAt;

    public void Describe(string title, string? description, DateTime? endsAt)
    {
        Require(SurveyStatus.Draft);
        SetTitle(title);
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        EndsAt = endsAt;
    }

    public void SetQuestions(IEnumerable<NewQuestion> questions, Func<Guid> newId)
    {
        Require(SurveyStatus.Draft);
        Questions.Clear();
        Questions.AddRange(questions.Select((question, order) => new SurveyQuestion(newId(), Id, order, question, newId)));
    }

    public void Publish(DateTime now)
    {
        Require(SurveyStatus.Draft);
        if (Questions.Count == 0)
        {
            throw new BusinessException(ErrorCodes.SurveyWithoutQuestions);
        }

        EnsureInFuture(EndsAt, now);
        Status = SurveyStatus.Published;
    }

    public void MoveEnd(DateTime endsAt, DateTime now)
    {
        Require(SurveyStatus.Published);
        EnsureInFuture(endsAt, now);
        EndsAt = endsAt;
    }

    /// <summary>Closed early, it ended now and not when it was planned to.</summary>
    public void Close(int invitedCount, int responseCount, DateTime now)
    {
        Require(SurveyStatus.Published);
        EndsAt = now < EndsAt ? now : EndsAt;
        Status = SurveyStatus.Closed;
        InvitedCount = invitedCount;
        ResponseCount = responseCount;
        InviteCode = null;
    }

    /// <summary>Makes a new link; the one before it stops working.</summary>
    public void RenewInviteCode()
    {
        RequireNotClosed();
        InviteCode = SecretToken.Create();
    }

    public void RemoveInviteCode() => InviteCode = null;

    public void RequireNotClosed()
    {
        if (Status == SurveyStatus.Closed)
        {
            throw new BusinessException(ErrorCodes.SurveyWrongStatus);
        }
    }

    public void Require(SurveyStatus status)
    {
        if (Status != status)
        {
            throw new BusinessException(ErrorCodes.SurveyWrongStatus);
        }
    }

    private void SetTitle(string title) => Title = Check.NotNullOrWhiteSpace(title, nameof(title), SurveyConstants.TitleMaxLength).Trim();

    private static void EnsureInFuture(DateTime? endsAt, DateTime now)
    {
        if (endsAt is null || endsAt <= now)
        {
            throw new BusinessException(ErrorCodes.SurveyEndNotInFuture);
        }
    }
}

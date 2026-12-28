using System;
using Orgyntra.Constants.Audit;
using Orgyntra.Enums.Audit;
using Orgyntra.Enums.Companies;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Entities.AuditEntries;

/// <summary>
/// One administrative action, never changed afterwards. Belongs to a company, or to the platform when it has none.
/// People are named by account only, so that the log keeps no second copy of their names and addresses.
/// </summary>
public class AuditEntry : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    public DateTime OccurredAt { get; private set; }

    public AuditAction Action { get; private set; }

    /// <summary>The account that did it; none when the application did it by itself.</summary>
    public Guid? ActorId { get; private set; }

    /// <summary>The name of the company, unit or survey at that time.</summary>
    public string? Subject { get; private set; }

    /// <summary>The account it was done to.</summary>
    public Guid? SubjectUserId { get; private set; }

    /// <summary>The role that was given.</summary>
    public CompanyRole? Role { get; private set; }

    protected AuditEntry()
    {
    }

    public AuditEntry(
        Guid id, Guid? tenantId, DateTime occurredAt, AuditAction action, Guid? actorId, string? subject, Guid? subjectUserId, CompanyRole? role)
        : base(id)
    {
        TenantId = tenantId;
        OccurredAt = occurredAt;
        Action = action;
        ActorId = actorId;
        Subject = Check.Length(subject, nameof(subject), AuditConstants.SubjectMaxLength);
        SubjectUserId = subjectUserId;
        Role = role;
    }
}

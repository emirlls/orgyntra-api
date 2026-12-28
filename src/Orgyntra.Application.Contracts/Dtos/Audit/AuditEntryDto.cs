using System;
using Orgyntra.Enums.Audit;
using Orgyntra.Enums.Companies;

namespace Orgyntra.Dtos.Audit;

public class AuditEntryDto
{
    public Guid Id { get; set; }

    public DateTime OccurredAt { get; set; }

    public AuditAction Action { get; set; }

    public AuditActor Actor { get; set; }

    /// <summary>The present name of the person; only when the actor is one.</summary>
    public string? ActorName { get; set; }

    /// <summary>The name of the company, unit or survey, or the covered address, it was done to.</summary>
    public string? Subject { get; set; }

    /// <summary>The present name of the person it was done to.</summary>
    public string? Person { get; set; }

    public CompanyRole? Role { get; set; }
}

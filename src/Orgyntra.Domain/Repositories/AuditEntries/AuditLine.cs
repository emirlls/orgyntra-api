using System;
using Orgyntra.Enums.Audit;
using Orgyntra.Enums.Companies;

namespace Orgyntra.Repositories.AuditEntries;

/// <summary>An entry with the present names of its people.</summary>
/// <param name="ByOutsider">The account that did it was never a member of the company: a platform administrator.</param>
public record AuditLine(
    Guid Id, DateTime OccurredAt, AuditAction Action, Guid? ActorId, string? ActorName, bool ByOutsider,
    string? Subject, string? SubjectUserName, CompanyRole? Role);

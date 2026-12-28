using System;

namespace Orgyntra.DomainServices.Participation;

/// <summary>All that the answers' side learns about a person.</summary>
public sealed record Participant(string Pseudonym, Guid? DepartmentId);

using System;

namespace Orgyntra.Dtos.Platform;

public class PlatformCompanyDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = default!;

    public DateTime CreationTime { get; set; }

    /// <summary>Null while the company is open.</summary>
    public DateTime? SuspendedAt { get; set; }

    public int MemberCount { get; set; }

    /// <summary>Published surveys, closed ones included.</summary>
    public int SurveyCount { get; set; }

    /// <summary>Of closed surveys.</summary>
    public int ResponseCount { get; set; }
}

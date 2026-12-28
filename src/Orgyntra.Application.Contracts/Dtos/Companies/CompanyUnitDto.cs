using System;

namespace Orgyntra.Dtos.Companies;

/// <summary>A department or a team.</summary>
public class CompanyUnitDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = default!;

    public int MemberCount { get; set; }
}

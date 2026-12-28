using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Orgyntra.Companies;

public class CompanyDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = default!;

    /// <summary>The signed-in member's role.</summary>
    public CompanyRole Role { get; set; }

    /// <summary>What that role may do; the client shows only these actions, the API enforces them.</summary>
    public IReadOnlyList<string> Permissions { get; set; } = [];
}

public class CompanyRenameInput
{
    [Required]
    [StringLength(CompanyConstants.NameMaxLength, MinimumLength = CompanyConstants.NameMinLength)]
    public string Name { get; set; } = default!;
}

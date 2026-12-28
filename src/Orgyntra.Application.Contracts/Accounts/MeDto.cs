using System;
using System.Collections.Generic;
using Orgyntra.Companies;

namespace Orgyntra.Accounts;

public class MeDto
{
    public Guid Id { get; set; }

    public string Email { get; set; } = default!;

    public string? Name { get; set; }

    public string? Surname { get; set; }

    public bool IsPlatformAdmin { get; set; }

    public List<MyCompanyDto> Companies { get; set; } = [];
}

public class MyCompanyDto
{
    /// <summary>Sent back in the <c>__tenant</c> header to work in this company.</summary>
    public Guid Id { get; set; }

    public string Name { get; set; } = default!;

    public CompanyRole Role { get; set; }
}

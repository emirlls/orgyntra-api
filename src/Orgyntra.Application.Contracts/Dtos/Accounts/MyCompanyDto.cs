using System;
using Orgyntra.Enums.Companies;

namespace Orgyntra.Dtos.Accounts;

public class MyCompanyDto
{
    /// <summary>Sent back in the <c>__tenant</c> header to work in this company.</summary>
    public Guid Id { get; set; }

    public string Name { get; set; } = default!;

    public CompanyRole Role { get; set; }
}

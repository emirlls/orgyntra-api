using System;
using System.Collections.Generic;

namespace Orgyntra.Dtos.Accounts;

public class MeDto
{
    public Guid Id { get; set; }

    public string Email { get; set; } = default!;

    public string? Name { get; set; }

    public string? Surname { get; set; }

    public bool IsPlatformAdmin { get; set; }

    public List<MyCompanyDto> Companies { get; set; } = [];
}

using System;

namespace Orgyntra.Dtos.Accounts;

public class SignUpResultDto
{
    public Guid CompanyId { get; set; }

    public string Email { get; set; } = default!;
}

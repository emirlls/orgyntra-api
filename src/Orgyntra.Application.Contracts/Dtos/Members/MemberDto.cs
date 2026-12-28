using System;
using System.Collections.Generic;
using Orgyntra.Enums.Companies;

namespace Orgyntra.Dtos.Members;

public class MemberDto
{
    public Guid Id { get; set; }

    public string? Name { get; set; }

    public string? Surname { get; set; }

    public string Email { get; set; } = default!;

    public CompanyRole Role { get; set; }

    public Guid? DepartmentId { get; set; }

    public List<Guid> TeamIds { get; set; } = [];
}

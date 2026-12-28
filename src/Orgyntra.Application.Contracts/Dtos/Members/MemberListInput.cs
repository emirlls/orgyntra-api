using System;
using Volo.Abp.Application.Dtos;

namespace Orgyntra.Dtos.Members;

public class MemberListInput : PagedResultRequestDto
{
    public string? Filter { get; set; }

    public Guid? DepartmentId { get; set; }

    public Guid? TeamId { get; set; }
}

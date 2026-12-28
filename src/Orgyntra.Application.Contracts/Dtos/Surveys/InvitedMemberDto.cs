using System;
using Volo.Abp.Application.Dtos;

namespace Orgyntra.Dtos.Surveys;

public class InvitedMemberDto : EntityDto<Guid>
{
    public Guid MemberId { get; set; }

    public string? Name { get; set; }

    public string? Surname { get; set; }

    public string Email { get; set; } = default!;
}

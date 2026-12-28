using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Orgyntra.Dtos.Teams;

public class TeamMembersInput
{
    [Required]
    [MinLength(1)]
    [MaxLength(500)]
    public List<Guid> MemberIds { get; set; } = [];
}

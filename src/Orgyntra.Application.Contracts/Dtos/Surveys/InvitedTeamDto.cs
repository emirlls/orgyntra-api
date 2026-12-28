using System;
using Volo.Abp.Application.Dtos;

namespace Orgyntra.Dtos.Surveys;

public class InvitedTeamDto : EntityDto<Guid>
{
    public Guid TeamId { get; set; }

    public string Name { get; set; } = default!;
}

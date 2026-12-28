using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Orgyntra.Dtos.Surveys;

public class SurveyInviteInput
{
    public bool Everyone { get; set; }

    [MaxLength(500)]
    public List<Guid> TeamIds { get; set; } = [];

    [MaxLength(500)]
    public List<Guid> MemberIds { get; set; } = [];
}

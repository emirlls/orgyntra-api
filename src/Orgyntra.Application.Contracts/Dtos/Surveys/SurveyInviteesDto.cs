using System;
using System.Collections.Generic;

namespace Orgyntra.Dtos.Surveys;

public class SurveyInviteesDto
{
    /// <summary>Everyone's invitation, when the whole company is invited.</summary>
    public Guid? EveryoneId { get; set; }

    public List<InvitedTeamDto> Teams { get; set; } = [];

    public List<InvitedMemberDto> Members { get; set; } = [];

    /// <summary>How many opened the link; who they are is not told, because it hints at who answered.</summary>
    public int LinkCount { get; set; }

    public string? InviteCode { get; set; }

    /// <summary>How many answered. Nobody is told who.</summary>
    public int ResponseCount { get; set; }

    /// <summary>People who may answer, each counted once.</summary>
    public int InvitedCount { get; set; }
}

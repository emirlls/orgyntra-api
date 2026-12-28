using System;

namespace Orgyntra.Dtos.Reports;

public class ReportListItemDto
{
    public Guid Id { get; set; }

    public string Title { get; set; } = default!;

    public DateTime EndsAt { get; set; }

    public int InvitedCount { get; set; }

    /// <summary>Can be more than were invited in the end: answers of someone uninvited later still count.</summary>
    public int ResponseCount { get; set; }

    /// <summary>Drafts that wait for a decision; none are counted for someone who may not make it.</summary>
    public int ThemesToReview { get; set; }
}

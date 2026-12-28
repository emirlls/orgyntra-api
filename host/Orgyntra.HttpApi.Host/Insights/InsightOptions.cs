using System;

namespace Orgyntra.Insights;

public class InsightOptions
{
    public const string Section = "Insights";

    /// <summary>Address of the AI service. Without one, written answers are not analysed.</summary>
    public string? ServiceUrl { get; set; }

    public string? ApiKey { get; set; }

    /// <summary>The model is shared, so it is used only at night; the hours are those of the time zone.</summary>
    public TimeOnly From { get; set; } = new(1, 0);

    public TimeOnly To { get; set; } = new(6, 0);

    public string TimeZone { get; set; } = "Europe/Istanbul";

    /// <param name="now">In UTC.</param>
    public bool IsTimeFor(DateTime now)
        => TimeOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, TimeZoneInfo.FindSystemTimeZoneById(TimeZone))).IsBetween(From, To);
}

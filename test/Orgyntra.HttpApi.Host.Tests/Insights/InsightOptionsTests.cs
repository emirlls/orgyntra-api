using System;
using Shouldly;
using Xunit;

namespace Orgyntra.Insights;

public class InsightOptionsTests
{
    [Theory]
    [InlineData(21, 59, false)]
    [InlineData(22, 0, true)]
    [InlineData(2, 59, true)]
    [InlineData(3, 0, false)]
    [InlineData(12, 0, false)]
    public void It_is_night_from_one_to_six_in_Istanbul(int hour, int minute, bool isNight)
        => new InsightOptions().IsTimeFor(new DateTime(2026, 12, 28, hour, minute, 0, DateTimeKind.Utc)).ShouldBe(isNight);
}

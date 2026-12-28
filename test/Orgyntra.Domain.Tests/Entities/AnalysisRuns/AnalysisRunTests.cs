using System;
using Orgyntra.Enums.Insights;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Orgyntra.Entities.AnalysisRuns;

public class AnalysisRunTests
{
    private static readonly DateTime Now = new(2026, 12, 28, 23, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void It_is_tried_three_times_with_longer_and_longer_pauses()
    {
        var run = new AnalysisRun(Guid.NewGuid(), Guid.NewGuid(), Now);
        run.Fail(Now);
        run.NextAttemptAt.ShouldBe(Now.AddMinutes(10));
        run.Fail(Now);
        run.NextAttemptAt.ShouldBe(Now.AddHours(1));
        run.Status.ShouldBe(AnalysisStatus.Waiting);
        run.Fail(Now);
        run.Status.ShouldBe(AnalysisStatus.Failed);

        run.Restart(Now);
        run.Status.ShouldBe(AnalysisStatus.Waiting);
        run.FailedAttempts.ShouldBe(0);
    }

    [Fact]
    public void Only_a_failed_one_can_be_restarted()
    {
        var run = new AnalysisRun(Guid.NewGuid(), Guid.NewGuid(), Now);
        Should.Throw<BusinessException>(() => run.Restart(Now));
        run.Complete("model", "prompt", Now);
        Should.Throw<BusinessException>(() => run.Restart(Now));
    }
}

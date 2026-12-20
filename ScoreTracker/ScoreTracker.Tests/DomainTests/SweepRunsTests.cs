using System;
using ScoreTracker.OfficialMirror.Domain;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class SweepRunsTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 26, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset LastSunday = new(2026, 10, 11, 16, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Sunday = LastSunday.AddDays(7);
    private static readonly DateTimeOffset Tuesday = Sunday.AddDays(2);
    private static readonly DateTimeOffset NextSunday = Sunday.AddDays(7);

    private static SnapshotRun Failed(int id, DateTimeOffset startedAt, string stage = SweepRuns.HighlightsStage,
        string? error = "Execution Timeout Expired", DateTimeOffset? lastProgressAt = null) =>
        new(id, startedAt, null, false, stage, 0, 0, 0, error, lastProgressAt ?? startedAt.AddMinutes(57));

    private static SnapshotRun Finished(int id, DateTimeOffset startedAt) =>
        new(id, startedAt, startedAt.AddMinutes(55), false, "Sealed", 0, 0, 0, null, startedAt.AddMinutes(52));

    [Fact]
    [Trait("Verifies", "SWEEP-015")]
    public void ACompleteDownloadAWeekAfterTheLatestFinishedWeekIsNext()
    {
        var next = SweepRuns.NextToFinish(new[] { Failed(27, Sunday) }, Finished(26, LastSunday), Now);

        Assert.Equal(27, next?.Id);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-015")]
    public void AMixWithNoFinishedWeekFinishesItsFirst()
    {
        Assert.Equal(27, SweepRuns.NextToFinish(new[] { Failed(27, Sunday) }, null, Now)?.Id);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-015")]
    public void ARunThatDiedBeforeItsDownloadFinishedIsNotFinished()
    {
        var next = SweepRuns.NextToFinish(new[] { Failed(27, Sunday, "ChartBoards") }, Finished(26, LastSunday),
            Now);

        Assert.Null(next);
    }

    [Fact]
    public void AFinishedRunIsNotFinishedAgain()
    {
        Assert.Null(SweepRuns.NextToFinish(new[] { Finished(27, Sunday) }, Finished(26, LastSunday), Now));
    }

    [Fact]
    [Trait("Verifies", "SWEEP-015")]
    public void TheSundayGoesBeforeItsReTrigger()
    {
        var next = SweepRuns.NextToFinish(new[] { Failed(28, Tuesday), Failed(27, Sunday) },
            Finished(26, LastSunday), Now);

        Assert.Equal(27, next?.Id);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-015")]
    public void OnceSundayIsFinishedTheReTriggerIsTooSoonAndTheNextSundayIsNext()
    {
        var next = SweepRuns.NextToFinish(new[] { Failed(28, Tuesday), Failed(29, NextSunday) },
            Finished(27, Sunday), Now);

        Assert.Equal(29, next?.Id);
    }

    [Fact]
    [Trait("Verifies", "SWEEP-015")]
    public void ARunStillWorkingOnItsWeekIsNotFinished()
    {
        var working = Failed(30, Now.AddHours(-1), error: null, lastProgressAt: Now.AddMinutes(-3));

        Assert.Null(SweepRuns.NextToFinish(new[] { working }, Finished(29, Now.AddDays(-7)), Now));
    }

    [Fact]
    [Trait("Verifies", "SWEEP-015")]
    public void ARunWhoseProcessDiedIsFinishedOnceItStopsBeating()
    {
        var killed = Failed(30, Now.AddHours(-2), error: null, lastProgressAt: Now.AddMinutes(-90));

        Assert.Equal(30, SweepRuns.NextToFinish(new[] { killed }, Finished(29, Now.AddDays(-7)), Now)?.Id);
    }
}

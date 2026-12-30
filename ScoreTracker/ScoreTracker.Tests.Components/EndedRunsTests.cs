using ScoreTracker.Catalog.Contracts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class EndedRunsTests
{
    private static readonly HardestPart Hardest = new(100m, 120m, "Brackets");

    private static EndedRuns Ended(params int[] seconds)
    {
        return EndedRuns.On(Hardest, seconds.Select(second => new EndedRun(second, RunEnding.Life, false, null, null, null)).ToArray());
    }

    [Fact]
    public void TheyEndWhereItsHardest()
    {
        var runs = Ended(Enumerable.Repeat(110, 12).Append(100).Append(120).Concat(Enumerable.Range(0, 12)).ToArray());

        Assert.Equal((26, 14, true), (runs.All.Count, runs.InHardestPart, runs.HardestPartIsCrowded));
        Assert.Null(runs.OftenEndAt);
    }

    [Fact]
    public void AnotherStretchIsCrowdedAndSpokenOfFromWhereItStarts()
    {
        var runs = Ended(4, 14, 20, 35, 36, 37, 38, 40, 41, 43, 44, 47, 52, 62, 65, 73, 102, 106);

        Assert.Equal((2, false, 35m), (runs.InHardestPart, runs.HardestPartIsCrowded, runs.OftenEndAt));
    }

    [Theory]
    [InlineData(new[] { 110, 111, 112, 113 }, false)]
    [InlineData(new[] { 110, 111, 112, 113, 10 }, true)]
    [InlineData(new[] { 110, 111, 112, 10, 30 }, false)]
    [InlineData(new[] { 110, 111, 112, 113, 0, 13, 26, 39, 52, 65, 78 }, true)]
    [InlineData(new[] { 110, 111, 112, 113, 0, 13, 26, 39, 52, 65, 78, 91 }, false)]
    public void ACrowdIsFourOfThemAndAThirdOnceFiveWerePlaced(int[] seconds, bool isCrowded)
    {
        Assert.Equal(isCrowded, Ended(seconds).HardestPartIsCrowded);
        Assert.Null(Ended(seconds).OftenEndAt);
    }

    [Fact]
    public void YoursIsTheLatestYouPlayedAndNotTheFurthest()
    {
        var steps = new ChartStepChartRecord("82626", DateTimeOffset.UnixEpoch, 5, true, StepChartVisibility.Full, 200, 200,
            Enumerable.Range(1, 200).Select(second => new StepChartRowRecord(second, 1, 1, 4, null)).ToArray(),
            Array.Empty<StepChartHoldRecord>(), Array.Empty<decimal>(), Array.Empty<StepChartSegmentRecord>(),
            Array.Empty<StepChartRangeRecord>());
        var today = new DateTimeOffset(2026, 12, 30, 0, 0, 0, TimeSpan.Zero);

        var runs = EndedRuns.On(null, EndedRuns.Place(steps, new[]
        {
            new ChartStageBreakRecord(96, false, true, ViewerPlayedAt: today.AddMonths(-3)),
            new ChartStageBreakRecord(74, false, true, ViewerPlayedAt: today.AddDays(-2)),
            new ChartStageBreakRecord(150, false, false)
        }));

        Assert.Equal(74m, runs.YoursEndedAt);
        Assert.Null(EndedRuns.None.YoursEndedAt);
    }
}

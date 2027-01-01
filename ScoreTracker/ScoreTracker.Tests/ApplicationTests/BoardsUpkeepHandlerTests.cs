using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.OfficialMirror.Application;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class BoardsUpkeepHandlerTests
{
    private static readonly DateTimeOffset Sunday = new(2026, 12, 27, 16, 30, 0, TimeSpan.Zero);

    private readonly Mock<IOfficialSnapshotRepository> _snapshots = new();

    private static SnapshotRun Sealed(DateTimeOffset at) => new(1, at, at.AddMinutes(43), false, "Sealed", 0, 0, 0, null, at.AddMinutes(43));

    private static SnapshotRun Failed(DateTimeOffset at) => new(2, at, null, false, "Highlights", 0, 0, 0, "boom", at.AddMinutes(42));

    private Task<BoardsUpkeepRecord> HandleAsync(params (MixEnum, SnapshotRun)[] runs)
    {
        _snapshots.Setup(s => s.GetUnfinishedAndLatestRuns(It.IsAny<CancellationToken>())).ReturnsAsync(runs);
        _snapshots.Setup(s => s.CountWhatWaits(new DateOnly(2026, 12, 29), It.IsAny<CancellationToken>())).ReturnsAsync(new WaitingOnTheBoards(6, 2, 38, 7));
        return new BoardsUpkeepHandler(_snapshots.Object, FakeDateTime.At(Sunday.AddDays(2)).Object).Handle(new GetBoardsUpkeepQuery(), CancellationToken.None);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-005")]
    public async Task AWeekToFinishIsCountedOnceForEachMixItWaitsOn()
    {
        var waits = await HandleAsync((MixEnum.Phoenix2, Sealed(Sunday.AddDays(-7))), (MixEnum.Phoenix2, Failed(Sunday)), (MixEnum.Phoenix, Failed(Sunday)));

        Assert.Equal((6, 2, 2), (waits.Renames, waits.MissingCharts, waits.RunsToFinish));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-002")]
    public async Task ItSaysHowManyOfTodaysImportsFailedOnPiuGame() => Assert.Equal(new ImportsTodayRecord(38, 7), (await HandleAsync()).Today);

    [Fact]
    [Trait("Verifies", "ADMIN-005")]
    public async Task AFailedRunOfAWeekThatIsSealedNeedsNoFinishing()
    {
        Assert.Equal(0, (await HandleAsync((MixEnum.Phoenix2, Sealed(Sunday)), (MixEnum.Phoenix2, Failed(Sunday.AddHours(-3))))).RunsToFinish);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-023")]
    public async Task TheLastReadIsPhoenix2sLatestAndSaysHowItEnded()
    {
        var failed = await HandleAsync((MixEnum.Phoenix2, Sealed(Sunday.AddDays(-7))), (MixEnum.Phoenix2, Failed(Sunday)), (MixEnum.Phoenix, Sealed(Sunday.AddDays(1))));
        var finished = await HandleAsync((MixEnum.Phoenix2, Sealed(Sunday)));

        Assert.Equal(new BoardsReadRecord(Sunday, null, true), failed.LastRead);
        Assert.Equal(new BoardsReadRecord(Sunday, Sunday.AddMinutes(43), false), finished.LastRead);
        Assert.Null((await HandleAsync()).LastRead);
    }

    [Theory]
    [Trait("Verifies", "ADMIN-023")]
    [InlineData(15, false)]
    [InlineData(16, true)]
    public async Task AReadThatHasntGotOnForFifteenMinutesCountsAsFailed(int minutesAgo, bool failed)
    {
        var now = Sunday.AddDays(2);
        var cutOff = new SnapshotRun(3, now.AddHours(-1), null, false, "ChartBoards", 400, 900, 0, null, now.AddMinutes(-minutesAgo));

        Assert.Equal(new BoardsReadRecord(now.AddHours(-1), null, failed), (await HandleAsync((MixEnum.Phoenix2, cutOff))).LastRead);
    }
}

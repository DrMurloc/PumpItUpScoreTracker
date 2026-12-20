using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetLedgerActivityStatsHandlerTests
{
    [Fact]
    [Trait("Verifies", "WELCOME-006")]
    public async Task ClipsThePulseToTheFirstDayWithActivity()
    {
        var stats = new Mock<ILedgerStatsRepository>();
        stats.Setup(s => s.GetTotals(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LedgerTotals(0, 0));
        stats.Setup(s => s.GetDailyVolumes(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new LedgerDayVolume(new DateOnly(2026, 7, 10), 33732),
                new LedgerDayVolume(new DateOnly(2026, 7, 3), 1072)
            });
        var handler = BuildHandler(stats);

        var result = await handler.Handle(new GetLedgerActivityStatsQuery(), CancellationToken.None);

        Assert.Equal(10, result.DailyVolumes.Count);
        Assert.Equal(new DateOnly(2026, 7, 3), result.DailyVolumes.First().Day);
        Assert.Equal(new DateOnly(2026, 7, 12), result.DailyVolumes.Last().Day);
        Assert.Equal(33732, result.DailyVolumes.Single(v => v.Day == new DateOnly(2026, 7, 10)).Count);
        Assert.Equal(1072, result.DailyVolumes.Single(v => v.Day == new DateOnly(2026, 7, 3)).Count);
        Assert.Equal(2, result.DailyVolumes.Count(v => v.Count > 0));
        Assert.Equal(result.DailyVolumes.OrderBy(v => v.Day), result.DailyVolumes);
    }

    [Fact]
    [Trait("Verifies", "WELCOME-006")]
    public async Task UsesTheFullWindowOnceActivityReachesTheFloor()
    {
        var stats = new Mock<ILedgerStatsRepository>();
        stats.Setup(s => s.GetTotals(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LedgerTotals(0, 0));
        stats.Setup(s => s.GetDailyVolumes(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new LedgerDayVolume(new DateOnly(2026, 6, 13), 5),
                new LedgerDayVolume(new DateOnly(2026, 7, 12), 9)
            });
        var handler = BuildHandler(stats);

        var result = await handler.Handle(new GetLedgerActivityStatsQuery(), CancellationToken.None);

        Assert.Equal(GetLedgerActivityStatsHandler.PulseDays, result.DailyVolumes.Count);
        Assert.Equal(new DateOnly(2026, 6, 13), result.DailyVolumes.First().Day);
        Assert.Equal(new DateOnly(2026, 7, 12), result.DailyVolumes.Last().Day);
    }

    [Fact]
    [Trait("Verifies", "WELCOME-006")]
    public async Task RequestsExactlyThirtyDaysEndingTodayUtc()
    {
        var stats = new Mock<ILedgerStatsRepository>();
        stats.Setup(s => s.GetTotals(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LedgerTotals(0, 0));
        stats.Setup(s => s.GetDailyVolumes(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<LedgerDayVolume>());
        var handler = BuildHandler(stats);

        await handler.Handle(new GetLedgerActivityStatsQuery(), CancellationToken.None);

        stats.Verify(s => s.GetDailyVolumes(
            new DateTimeOffset(2026, 6, 13, 0, 0, 0, TimeSpan.Zero),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WELCOME-005")]
    public async Task SumsBothScoreModelsIntoTheHeadlineTotal()
    {
        var stats = new Mock<ILedgerStatsRepository>();
        stats.Setup(s => s.GetTotals(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LedgerTotals(996233, 17274));
        stats.Setup(s => s.GetDailyVolumes(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<LedgerDayVolume>());
        var handler = BuildHandler(stats);

        var result = await handler.Handle(new GetLedgerActivityStatsQuery(), CancellationToken.None);

        Assert.Equal(996233, result.PhoenixRecordCount);
        Assert.Equal(17274, result.LegacyAttemptCount);
        Assert.Equal(1013507, result.TotalRecords);
    }

    private static GetLedgerActivityStatsHandler BuildHandler(Mock<ILedgerStatsRepository> stats)
    {
        var clock = FakeDateTime.At(2026, 7, 12, 22, 30, 0);
        return new GetLedgerActivityStatsHandler(stats.Object, clock.Object);
    }
}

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
        var handler = BuildHandler(new LedgerCount(0, 0, new[]
            {
                new LedgerDayVolume(new DateOnly(2026, 7, 10), 33732),
                new LedgerDayVolume(new DateOnly(2026, 7, 3), 1072)
            }));

        var result = await handler.Handle(new GetLedgerActivityStatsQuery(), CancellationToken.None);

        Assert.Equal(10, result!.DailyVolumes.Count);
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
        var handler = BuildHandler(new LedgerCount(0, 0, new[]
            {
                new LedgerDayVolume(new DateOnly(2026, 6, 13), 5),
                new LedgerDayVolume(new DateOnly(2026, 7, 12), 9)
            }));

        var result = await handler.Handle(new GetLedgerActivityStatsQuery(), CancellationToken.None);

        Assert.Equal(GetLedgerActivityStatsHandler.PulseDays, result!.DailyVolumes.Count);
        Assert.Equal(new DateOnly(2026, 6, 13), result.DailyVolumes.First().Day);
        Assert.Equal(new DateOnly(2026, 7, 12), result.DailyVolumes.Last().Day);
    }

    [Fact]
    [Trait("Verifies", "WELCOME-006")]
    [Trait("Verifies", "WELCOME-016")]
    public async Task ADayThatLeftTheWindowSinceTheLastCountIsNotDrawn()
    {
        var handler = BuildHandler(new LedgerCount(0, 0, new[]
        {
            new LedgerDayVolume(new DateOnly(2026, 6, 12), 7), new LedgerDayVolume(new DateOnly(2026, 7, 11), 9)
        }));

        var result = await handler.Handle(new GetLedgerActivityStatsQuery(), CancellationToken.None);

        Assert.Equal(GetLedgerActivityStatsHandler.PulseDays, result!.DailyVolumes.Count);
        Assert.Equal(9, result.DailyVolumes.Sum(v => v.Count));
        Assert.Equal(new LedgerDayVolume(new DateOnly(2026, 7, 12), 0), result.DailyVolumes.Last());
    }

    [Fact]
    [Trait("Verifies", "WELCOME-016")]
    public async Task ThereIsNothingToShowBeforeTheFirstCount()
    {
        Assert.Null(await BuildHandler(null).Handle(new GetLedgerActivityStatsQuery(), CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "WELCOME-005")]
    public async Task SumsBothScoreModelsIntoTheHeadlineTotal()
    {
        var handler = BuildHandler(new LedgerCount(996233, 17274, Array.Empty<LedgerDayVolume>()));

        var result = await handler.Handle(new GetLedgerActivityStatsQuery(), CancellationToken.None);

        Assert.Equal(996233, result!.PhoenixRecordCount);
        Assert.Equal(17274, result.LegacyAttemptCount);
        Assert.Equal(1013507, result.TotalRecords);
    }

    private static GetLedgerActivityStatsHandler BuildHandler(LedgerCount? last)
    {
        var stats = new Mock<ILedgerStatsRepository>();
        stats.Setup(s => s.GetLastCount(It.IsAny<CancellationToken>())).ReturnsAsync(last);
        return new GetLedgerActivityStatsHandler(stats.Object, FakeDateTime.At(2026, 7, 12, 22, 30, 0).Object);
    }
}

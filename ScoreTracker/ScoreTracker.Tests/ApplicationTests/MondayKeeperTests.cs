using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Application;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class MondayKeeperTests
{
    private static readonly DateOnly Monday = new(2026, 12, 21);

    private readonly Mock<IDateTimeOffsetAccessor> _clock = FakeDateTime.At(At("2026-12-21T05:20:00Z"));
    private readonly Mock<ILeaderboardMondayRepository> _mondays = new();
    private readonly List<PlayerStatsRecord> _ratings = new();
    private readonly List<(Guid UserId, PlayerNumber Number)> _numbers = new();
    private readonly List<User> _players = new();
    private readonly List<(DateOnly Monday, IReadOnlyList<MondayFigure> Figures)> _kept = new();
    private readonly MixStandingsReader _standings;
    private readonly MondayKeeper _keeper;

    public MondayKeeperTests()
    {
        var ratings = new Mock<IPlayerStatsReader>();
        ratings.Setup(r => r.GetEveryonesStats(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _ratings.Select(r => (r, new HardmodeTotals(0, 0, 0, 0, 0, 0))).ToArray());
        var numbers = new Mock<IPlayerNumberRepository>();
        numbers.Setup(n => n.GetNumbers(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<PlayerNumberKind>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _numbers.ToLookup(n => n.UserId, n => n.Number));
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetCoOpCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        var users = new Mock<IUserReader>();
        users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _players.ToArray());
        var entries = new Mock<IChallengeEntryReader>();
        entries.Setup(e => e.GetFirstBoards(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FirstBoards(null, null));
        _mondays.Setup(m => m.GetFigures(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MondayFigure>().ToLookup(f => f.UserId));
        _mondays.Setup(m => m.Replace(MixEnum.Phoenix2, It.IsAny<DateOnly>(), It.IsAny<IReadOnlyList<MondayFigure>>(),
                It.IsAny<CancellationToken>()))
            .Callback<MixEnum, DateOnly, IReadOnlyList<MondayFigure>, CancellationToken>((_, monday, figures, _) =>
            {
                _kept.Add((monday, figures));
                Kept(monday);
            })
            .Returns(Task.CompletedTask);
        _standings = new MixStandingsReader(ratings.Object, Mock.Of<IScoreReader>(), numbers.Object, _mondays.Object,
            entries.Object, charts.Object, users.Object, new MemoryCache(new MemoryCacheOptions()), _clock.Object);
        _keeper = new MondayKeeper(_standings, _mondays.Object, _clock.Object);
    }

    private static DateTimeOffset At(string time) => DateTimeOffset.Parse(time);

    private void Kept(DateOnly? monday)
    {
        _mondays.Setup(m => m.GetMonday(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync(monday);
    }

    private User Player(string name, double pumbility, bool isPublic = true)
    {
        var player = new UserBuilder().WithName(name).WithIsPublic(isPublic).Build();
        _players.Add(player);
        _ratings.Add(new PlayerStatsRecordBuilder().WithUserId(player.Id).WithPumbility(pumbility).Build());
        return player;
    }

    private Task Run(string time)
    {
        _clock.SetupGet(c => c.Now).Returns(At(time));
        return _keeper.Keep(MixEnum.Phoenix2, CancellationToken.None);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    [Trait("Verifies", "BOARDS-019")]
    public async Task EveryFigureABoardRanksByIsKeptUnroundedPrivatePlayersIncluded()
    {
        var hidden = Player("PlayerOne", 17_828.405, isPublic: false);
        var entrant = Player("PlayerTwo", 0);
        _numbers.Add((entrant.Id, new PlayerNumber(PlayerNumberKind.WeeklyCharts, 1_334.705, 1)));
        _numbers.Add((entrant.Id, new PlayerNumber(PlayerNumberKind.DailyStep, 0, 1)));

        await Run("2026-12-21T05:20:00Z");

        var (monday, figures) = Assert.Single(_kept);
        Assert.Equal(Monday, monday);
        Assert.Equal(new[]
        {
            new MondayFigure(hidden.Id, LeaderboardKind.Pumbility, 17_828.405),
            new MondayFigure(entrant.Id, LeaderboardKind.WeeklyCharts, 1_334.705)
        }, figures);
    }

    [Theory]
    [InlineData("2026-12-21T05:20:00Z", true)]
    [InlineData("2026-12-21T14:05:00Z", true)]
    [InlineData("2026-12-22T04:59:00Z", true)]
    [InlineData("2026-12-21T04:59:00Z", false)]
    [InlineData("2026-12-22T05:20:00Z", false)]
    [InlineData("2026-12-27T05:20:00Z", false)]
    [Trait("Verifies", "NUMBERS-009")]
    public async Task TheFirstFiguresWaitForAMondayHoweverLateItsRunIs(string run, bool keeps)
    {
        Player("PlayerOne", 900);

        await Run(run);

        Assert.Equal(keeps ? new[] { Monday } : Array.Empty<DateOnly>(), _kept.Select(k => k.Monday));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    [Trait("Verifies", "BOARDS-019")]
    public async Task ASecondRunInTheSameWeekLeavesTheFirstOnesFigures()
    {
        Player("PlayerOne", 900);

        await Run("2026-12-21T05:20:00Z");
        await Run("2026-12-21T16:00:00Z");
        await Run("2026-12-24T05:20:00Z");
        Assert.Single(_kept);

        await Run("2026-12-28T05:20:00Z");
        Assert.Equal(new[] { Monday, Monday.AddDays(7) }, _kept.Select(k => k.Monday));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    [Trait("Verifies", "BOARDS-019")]
    public async Task AMissedMondayIsMadeUpForByTheNextRun()
    {
        Player("PlayerOne", 900);
        Kept(Monday.AddDays(-7));

        await Run("2026-12-22T05:20:00Z");
        await Run("2026-12-23T05:20:00Z");

        Assert.Equal(new[] { Monday }, _kept.Select(k => k.Monday));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    public async Task WhatIsKeptIsWhatIsStoredNowNotWhatWasReadAMinuteAgo()
    {
        var player = Player("PlayerOne", 900);
        await _standings.Read(MixEnum.Phoenix2, CancellationToken.None);
        _ratings[0] = new PlayerStatsRecordBuilder().WithUserId(player.Id).WithPumbility(950).Build();

        await Run("2026-12-21T05:20:00Z");

        Assert.Equal(950, Assert.Single(_kept).Figures.Single(f => f.Board == LeaderboardKind.Pumbility).Value);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    [Trait("Verifies", "NUMBERS-011")]
    public async Task TheNumbersHaveNoArrowsSoMondayKeepsNoneOfThem()
    {
        var player = Player("PlayerOne", 900);
        foreach (var kind in Enum.GetValues<PlayerNumberKind>()) _numbers.Add((player.Id, new PlayerNumber(kind, 1_000, 10)));

        await _keeper.Keep(MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal(new[] { LeaderboardKind.Pumbility, LeaderboardKind.WeeklyCharts, LeaderboardKind.DailyStep },
            Assert.Single(_kept).Figures.Select(f => f.Board).Order());
    }
}

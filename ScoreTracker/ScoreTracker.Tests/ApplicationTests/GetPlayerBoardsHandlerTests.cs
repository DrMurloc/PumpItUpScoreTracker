using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestData;
using ScoreTracker.WeeklyChallenge.Application;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.WeeklyChallenge.Domain;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetPlayerBoardsHandlerTests
{
    private static readonly Guid Player = Guid.NewGuid();
    private static readonly Guid D22 = Guid.NewGuid();
    private static readonly Guid S18 = Guid.NewGuid();
    private static readonly DateOnly LastWeek = new(2026, 12, 14);
    private static readonly DateOnly ThisWeek = new(2026, 12, 21);
    private static readonly DateTimeOffset NextRotation = new(2026, 12, 28, 5, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Today = new(2026, 12, 24, 5, 0, 7, TimeSpan.Zero);

    private readonly Mock<IWeeklyTournamentRepository> _weekly = new();
    private readonly Mock<IWeeklyHistoryRepository> _history = new();
    private readonly Mock<IDailyStepRepository> _daily = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ICurrentUserAccessor> _viewer = new();

    public GetPlayerBoardsHandlerTests()
    {
        GivenThePlayerIsPublic(true);
        GivenFinishedWeeks();
        GivenThisWeek(Array.Empty<Guid>());
        GivenFinishedDays();
    }

    private void GivenThePlayerIsPublic(bool isPublic)
    {
        _users.Setup(u => u.GetUser(Player, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserBuilder().WithId(Player).WithIsPublic(isPublic).Build());
    }

    private void GivenFinishedWeeks(params PlayerBoards.WeeklyChart[] entries)
    {
        _history.Setup(h => h.GetFinishedWeeks(MixEnum.Phoenix2, Player, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entries);
    }

    private void GivenThisWeek(Guid[] charts, params WeeklyTournamentEntry[] entries)
    {
        _weekly.Setup(w => w.GetWeeklyCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts.Select(chart => new WeeklyTournamentChart(chart, NextRotation)).ToArray());
        _weekly.Setup(w => w.GetEntries(MixEnum.Phoenix2, null, It.IsAny<CancellationToken>())).ReturnsAsync(entries);
    }

    private void GivenFinishedDays(params DailyStepHistoryRecord[] days)
    {
        _daily.Setup(d => d.GetUserHistory(MixEnum.Phoenix2, Player, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, Guid _, int take, CancellationToken _) => days.Take(take));
    }

    private void GivenToday(Guid chart, bool isLimbo, params DailyStepEntry[] entries)
    {
        _daily.Setup(d => d.GetCurrentChart(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DailyStepBoard(chart, Today, isLimbo, Today.AddDays(1)));
        _daily.Setup(d => d.GetEntries(MixEnum.Phoenix2, chart, It.IsAny<CancellationToken>())).ReturnsAsync(entries);
    }

    private static WeeklyTournamentEntry Entry(Guid player, Guid chart, int score, bool isBroken = false)
    {
        return new WeeklyTournamentEntry(player, chart, score, PhoenixPlate.FairGame, isBroken, null, 20);
    }

    private static DailyStepEntry Step(Guid player, int score, bool isBroken = false)
    {
        return new DailyStepEntry(player, S18, score, null, isBroken, 20, ChallengeEntrySource.Official);
    }

    private static DailyStepHistoryRecord Day(int daysAgo, bool isLimbo = false)
    {
        return new DailyStepHistoryRecord(Today.AddDays(-daysAgo), D22, isLimbo, 2, 3, 690_000, null, false);
    }

    private Task<PlayerBoards> Boards()
    {
        return new GetPlayerBoardsHandler(_weekly.Object, _history.Object, _daily.Object,
                new UserAccessService(_viewer.Object, _users.Object))
            .Handle(new GetPlayerBoardsQuery(Player, MixEnum.Phoenix2), CancellationToken.None);
    }

    [Fact]
    [Trait("Verifies", "SESSION-001")]
    public async Task NobodyElseReadsAPrivatePlayersBoards()
    {
        GivenThePlayerIsPublic(false);
        GivenThisWeek(new[] { D22 }, Entry(Player, D22, 950_000));
        GivenFinishedDays(Day(1));

        var boards = await Boards();

        Assert.Empty(boards.WeeklyCharts);
        Assert.Empty(boards.DailySteps);

        _viewer.Setup(c => c.IsLoggedIn).Returns(true);
        _viewer.Setup(c => c.User).Returns(new UserBuilder().WithId(Player).Build());
        Assert.Single((await Boards()).WeeklyCharts);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-009")]
    public async Task ThisWeeksChartsSayWhereTheyStandNowAndEarlierOnesHowTheyEnded()
    {
        var finished = new PlayerBoards.WeeklyChart(LastWeek, D22, 940_000, 1, 9, false);
        GivenFinishedWeeks(finished);
        GivenThisWeek(new[] { D22, S18 }, Entry(Guid.NewGuid(), D22, 990_000), Entry(Guid.NewGuid(), D22, 970_000, true),
            Entry(Player, D22, 960_000), Entry(Guid.NewGuid(), D22, 960_000), Entry(Guid.NewGuid(), S18, 990_000));

        Assert.Equal(new[] { finished, new PlayerBoards.WeeklyChart(ThisWeek, D22, 960_000, 3, 4, true) },
            (await Boards()).WeeklyCharts);
    }

    [Fact]
    public async Task AWeekKeptBeforeItsBoardWasClearedIsToldOnce()
    {
        var finished = new PlayerBoards.WeeklyChart(ThisWeek, D22, 960_000, 1, 1, false);
        GivenFinishedWeeks(finished);
        GivenThisWeek(new[] { D22 }, Entry(Player, D22, 960_000));

        Assert.Equal(finished, Assert.Single((await Boards()).WeeklyCharts));
    }

    [Fact]
    [Trait("Verifies", "DAILY-005")]
    public async Task OnALimboDayTheLowestPassIsFirst()
    {
        GivenFinishedDays(Day(1), Day(5, true));
        GivenToday(S18, true, Step(Guid.NewGuid(), 720_000), Step(Player, 650_000), Step(Guid.NewGuid(), 600_000, true));

        Assert.Equal(new[]
        {
            new PlayerBoards.DailyStep(new DateOnly(2026, 12, 19), D22, 690_000, 2, 3, false, true),
            new PlayerBoards.DailyStep(new DateOnly(2026, 12, 23), D22, 690_000, 2, 3, false, false),
            new PlayerBoards.DailyStep(new DateOnly(2026, 12, 24), S18, 650_000, 1, 2, true, true)
        }, (await Boards()).DailySteps);
    }

    [Fact]
    [Trait("Verifies", "DAILY-005")]
    public async Task ABrokenEntryHasAPlaceOnANormalDayAlone()
    {
        GivenToday(S18, false, Step(Guid.NewGuid(), 910_000), Step(Player, 930_000, true));
        var step = Assert.Single((await Boards()).DailySteps);
        Assert.Equal((1, 2), (step.Place, step.Players));

        GivenToday(S18, true, Step(Guid.NewGuid(), 910_000), Step(Player, 530_000, true));
        Assert.Empty((await Boards()).DailySteps);
    }

    [Fact]
    public async Task EveryDayIsThereHoweverMany()
    {
        GivenFinishedDays(Enumerable.Range(1, 400).Select(daysAgo => Day(daysAgo)).ToArray());

        var days = (await Boards()).DailySteps;

        Assert.Equal(400, days.Count);
        Assert.Equal(days.OrderBy(step => step.Day), days);
    }
}

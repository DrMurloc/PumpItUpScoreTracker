using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Application;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Messages;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.ArchitectureTests;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class PlayerNumberSagaTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 4, 20, 0, 0, TimeSpan.Zero);
    private static readonly Guid PlayerOne = Guid.NewGuid();
    private static readonly Guid PlayerTwo = Guid.NewGuid();

    private static readonly MixEnum[] MixesWithNumbers =
        { MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.Rise, MixEnum.RiseArcade };

    private readonly Mock<IDateTimeOffsetAccessor> _clock = FakeDateTime.At(Start);
    private readonly Mock<IStoredScoreReader> _stored = new();
    private readonly Mock<IScoreReader> _scores = new();
    private readonly Mock<IChallengeEntryReader> _entries = new();
    private readonly Mock<ILeaderboardMondayRepository> _mondays = new();
    private readonly Mock<IPlayerStatsReader> _ratings = new();
    private readonly List<(MixEnum Mix, DateOnly Monday, IReadOnlyList<MondayFigure> Figures)> _kept = new();
    private readonly List<WeekEntry> _weekly = new();
    private readonly List<DayEntry> _daily = new();
    private readonly Mock<IPlayerNumberRepository> _numbers = new();
    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<IDailyStepReader> _dailySteps = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IMessageScheduler> _scheduler = new();
    private readonly List<(MixEnum Mix, Guid UserId, IReadOnlyList<PlayerNumber> Numbers)> _saved = new();
    private readonly List<(MixEnum Mix, IReadOnlyList<(Guid UserId, PlayerNumber Number)> Numbers)> _savedForEveryone = new();

    private readonly Chart _chart = new ChartBuilder().WithLevel(20).Build();
    private readonly PlayerNumberSaga _saga;

    public PlayerNumberSagaTests()
    {
        GivenSongLength(TimeSpan.FromSeconds(120));
        _mediator.Setup(m => m.Send(It.IsAny<GetHoldTickProfileQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HoldTickProfile(Array.Empty<HoldTickLevelStat>(), Array.Empty<HoldTickChartStat>(),
                Array.Empty<HoldTickChartStat>(), Array.Empty<HoldTickChartStat>()));
        _dailySteps.Setup(d => d.GetLimboDays(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<LimboDay>());
        _stored.Setup(s => s.GetPlayers(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());
        _numbers.Setup(n => n.GetPlayers(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());
        _numbers.Setup(n => n.Save(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<IReadOnlyList<PlayerNumber>>(),
                It.IsAny<CancellationToken>()))
            .Callback<MixEnum, Guid, IReadOnlyList<PlayerNumber>, CancellationToken>((mix, userId, numbers, _) =>
                _saved.Add((mix, userId, numbers)))
            .Returns(Task.CompletedTask);
        _numbers.Setup(n => n.SaveForEveryone(It.IsAny<MixEnum>(),
                It.IsAny<IReadOnlyList<(Guid UserId, PlayerNumber Number)>>(), It.IsAny<CancellationToken>()))
            .Callback<MixEnum, IReadOnlyList<(Guid UserId, PlayerNumber Number)>, CancellationToken>(
                (mix, numbers, _) => _savedForEveryone.Add((mix, numbers)))
            .Returns(Task.CompletedTask);
        foreach (var mix in Enum.GetValues<MixEnum>()) GivenChartFirsts(mix);
        _stored.Setup(s => s.GetBestPlacements(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ChartPlacement>());
        _entries.Setup(e => e.GetPlayers(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());
        _entries.Setup(e => e.GetWeeklyEntries(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IReadOnlyCollection<Guid> players, CancellationToken _) =>
                _weekly.Where(e => players.Contains(e.UserId)).ToArray());
        _entries.Setup(e => e.GetDailyEntries(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IReadOnlyCollection<Guid> players, CancellationToken _) =>
                _daily.Where(e => players.Contains(e.UserId)).ToArray());
        _entries.Setup(e => e.GetFirstBoards(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FirstBoards(null, null));
        _numbers.Setup(n => n.GetNumbers(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<PlayerNumberKind>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum mix, IReadOnlyCollection<PlayerNumberKind> kinds, CancellationToken _) => _saved
                .Where(s => s.Mix == mix).SelectMany(s => s.Numbers.Select(n => (s.UserId, Number: n)))
                .Where(n => kinds.Contains(n.Number.Kind)).ToLookup(n => n.UserId, n => n.Number));
        _ratings.Setup(r => r.GetEveryonesStats(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<(PlayerStatsRecord, HardmodeTotals)>());
        _mondays.Setup(m => m.GetFigures(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MondayFigure>().ToLookup(f => f.UserId));
        _mondays.Setup(m => m.Replace(It.IsAny<MixEnum>(), It.IsAny<DateOnly>(),
                It.IsAny<IReadOnlyList<MondayFigure>>(), It.IsAny<CancellationToken>()))
            .Callback<MixEnum, DateOnly, IReadOnlyList<MondayFigure>, CancellationToken>((mix, monday, figures, _) =>
                _kept.Add((mix, monday, figures)))
            .Returns(Task.CompletedTask);
        var users = new Mock<IUserReader>();
        users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) =>
                ids.Select(id => new UserBuilder().WithId(id).Build()).ToArray());
        var standings = new MixStandingsReader(_ratings.Object, Mock.Of<IScoreReader>(), _numbers.Object,
            _mondays.Object, _entries.Object, _charts.Object, users.Object, new MemoryCache(new MemoryCacheOptions()),
            _clock.Object);
        GivenPlays(PlayerOne, 1);
        GivenPlays(PlayerTwo, 1);
        _saga = new PlayerNumberSaga(_stored.Object, _scores.Object, _entries.Object, _numbers.Object,
            new MondayKeeper(standings, _mondays.Object, _clock.Object), _charts.Object,
            _dailySteps.Object, _mediator.Object, new BusyPlayers(), _scheduler.Object, _clock.Object,
            NullLogger<PlayerNumberSaga>.Instance);
    }

    private void GivenSongLength(TimeSpan length)
    {
        _charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                It.IsAny<IEnumerable<Guid>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { _chart with { Song = _chart.Song with { Duration = length } } });
    }

    private void GivenPlays(Guid userId, int plays)
    {
        _stored.Setup(s => s.GetStoredScores(It.IsAny<MixEnum>(), userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StoredScores(Array.Empty<RecordedPhoenixScore>(),
                Enumerable.Range(0, plays)
                    .Select(i => new PlayBuilder().On(_chart).At(Start.AddMinutes(3 * i)).Build()).ToArray(),
                Array.Empty<ScoreJournalEntry>(), Array.Empty<PassOutsidePlays>()));
    }

    private void GivenChartFirsts(MixEnum mix, params ChartFirsts[] players)
    {
        _stored.Setup(s => s.GetChartFirsts(mix, It.IsAny<CancellationToken>())).ReturnsAsync(players);
    }

    private void GivenPlayers(MixEnum mix, params Guid[] players)
    {
        _stored.Setup(s => s.GetPlayers(mix, It.IsAny<CancellationToken>())).ReturnsAsync(players);
    }

    private static ConsumeContext<T> Message<T>(T message) where T : class
    {
        var context = new Mock<ConsumeContext<T>>();
        context.SetupGet(c => c.Message).Returns(message);
        context.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return context.Object;
    }

    private Task Change(int second, Guid? userId = null, MixEnum mix = MixEnum.Phoenix2)
    {
        _clock.SetupGet(c => c.Now).Returns(Start.AddSeconds(second));
        return _saga.Consume(Message(new StoredScoresChangedEvent(userId ?? PlayerOne, mix)));
    }

    private Task Enter(int second, Guid? userId = null, MixEnum mix = MixEnum.Phoenix2)
    {
        _clock.SetupGet(c => c.Now).Returns(Start.AddSeconds(second));
        return _saga.Consume(Message(new ChallengeEntriesChangedEvent(userId ?? PlayerOne, mix)));
    }

    private void GivenAWeeklyEntry(Guid userId, int score = 990_000)
    {
        _weekly.Add(new WeekEntry(userId, new DateOnly(2026, 11, 30), true, _chart.Id, score, null, false));
    }

    private Task Wake(int second, Guid? userId = null, MixEnum mix = MixEnum.Phoenix2)
    {
        _clock.SetupGet(c => c.Now).Returns(Start.AddSeconds(second));
        return _saga.Consume(Message(new PlayerNumberSaga.CountOnceQuietCommand(userId ?? PlayerOne, mix)));
    }

    private Task RunTheNight()
    {
        return _saga.Consume(Message(new RebuildLeaderboardsCommand()));
    }

    private void VerifyWakeUps(int second, Guid userId, MixEnum mix, Times times)
    {
        _scheduler.Verify(s => s.SchedulePublish(Start.AddSeconds(second).UtcDateTime,
            new PlayerNumberSaga.CountOnceQuietCommand(userId, mix), It.IsAny<CancellationToken>()), times);
    }

    private double Saved(PlayerNumberKind kind)
    {
        return _saved[^1].Numbers.Single(n => n.Kind == kind).Value;
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-008")]
    public async Task TenPlaysInARowCauseOneCountThirtySecondsAfterTheLast()
    {
        for (var play = 0; play < 10; play++) await Change(play * 10);

        VerifyWakeUps(30, PlayerOne, MixEnum.Phoenix2, Times.Once());
        await Wake(30);
        Assert.Empty(_saved);
        VerifyWakeUps(120, PlayerOne, MixEnum.Phoenix2, Times.Once());
        _scheduler.Verify(s => s.SchedulePublish(It.IsAny<DateTime>(),
            It.IsAny<PlayerNumberSaga.CountOnceQuietCommand>(), It.IsAny<CancellationToken>()), Times.Exactly(2));

        await Wake(120);
        Assert.Equal((MixEnum.Phoenix2, PlayerOne), (Assert.Single(_saved).Mix, _saved[0].UserId));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-008")]
    public async Task AChangeAfterACountIsWaitedForAnew()
    {
        await Change(0);
        await Wake(30);
        await Change(45);

        VerifyWakeUps(75, PlayerOne, MixEnum.Phoenix2, Times.Once());
        await Wake(75);
        Assert.Equal(2, _saved.Count);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-008")]
    public async Task AWeeklyOrDailyEntryChangesTheSumsThirtySecondsAfterTheLastOne()
    {
        await Enter(0);
        GivenAWeeklyEntry(PlayerOne);
        _daily.Add(new DayEntry(PlayerOne, new DateOnly(2026, 12, 4), true, false, _chart.Id, 950_000, null, false));
        await Enter(12);

        VerifyWakeUps(30, PlayerOne, MixEnum.Phoenix2, Times.Once());
        await Wake(30);
        Assert.Empty(_saved);
        await Wake(42);

        Assert.Equal(PlayerOne, Assert.Single(_saved).UserId);
        Assert.True(Saved(PlayerNumberKind.WeeklyCharts) > 0);
        Assert.True(Saved(PlayerNumberKind.DailyStep) > 0);
        Assert.Equal(1, Saved(PlayerNumberKind.Plays));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-008")]
    public async Task AnImportThatSavesEntriesAndScoresIsCountedOnce()
    {
        await Enter(0);
        await Enter(1);
        await Change(4);
        await Wake(30);
        await Wake(34);

        Assert.Single(_saved);
        _scheduler.Verify(s => s.SchedulePublish(It.IsAny<DateTime>(),
            It.IsAny<PlayerNumberSaga.CountOnceQuietCommand>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-008")]
    public async Task EachPlayerAndMixIsWaitedForApart()
    {
        await Change(0);
        await Change(5, PlayerTwo);
        await Change(10, mix: MixEnum.Phoenix);

        VerifyWakeUps(30, PlayerOne, MixEnum.Phoenix2, Times.Once());
        VerifyWakeUps(35, PlayerTwo, MixEnum.Phoenix2, Times.Once());
        VerifyWakeUps(40, PlayerOne, MixEnum.Phoenix, Times.Once());

        await Wake(30);
        Assert.Equal((MixEnum.Phoenix2, PlayerOne), (Assert.Single(_saved).Mix, _saved[0].UserId));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-007")]
    public async Task AChangeOnAMixWithNoNumbersIsLeftAlone()
    {
        await Change(0, mix: MixEnum.XX);

        _scheduler.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-008")]
    public async Task ACountIsWorkedOutFromWhatsStoredNowSoAnUndoTakesItsPlaysBack()
    {
        GivenPlays(PlayerOne, 43);
        await Change(0);
        await Wake(30);
        Assert.Equal(43, Saved(PlayerNumberKind.Plays));

        GivenPlays(PlayerOne, 12);
        await Change(60);
        await Wake(90);
        Assert.Equal(12, Saved(PlayerNumberKind.Plays));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-015")]
    public async Task AScoreThatTakesSomebodysFirstChangesBothPlayersOnceItsQuiet()
    {
        GivenChartFirsts(MixEnum.Rise, new ChartFirsts(PlayerOne, 4, 60, 900), new ChartFirsts(PlayerTwo, 0, 41, 900));
        await Change(0, PlayerTwo, MixEnum.Rise);
        GivenChartFirsts(MixEnum.Rise, new ChartFirsts(PlayerOne, 3, 60, 901), new ChartFirsts(PlayerTwo, 1, 42, 901));
        Assert.Empty(_savedForEveryone);

        await Wake(30, PlayerTwo, MixEnum.Rise);

        var (mix, numbers) = Assert.Single(_savedForEveryone);
        Assert.Equal(MixEnum.Rise, mix);
        Assert.Equal(new[]
        {
            (PlayerOne, new PlayerNumber(PlayerNumberKind.ChartFirsts, 3)),
            (PlayerOne, new PlayerNumber(PlayerNumberKind.ChartsPlayed, 60)),
            (PlayerOne, new PlayerNumber(PlayerNumberKind.ChartsThatCount, 901)),
            (PlayerTwo, new PlayerNumber(PlayerNumberKind.ChartFirsts, 1)),
            (PlayerTwo, new PlayerNumber(PlayerNumberKind.ChartsPlayed, 42)),
            (PlayerTwo, new PlayerNumber(PlayerNumberKind.ChartsThatCount, 901))
        }, numbers);
        Assert.Equal((MixEnum.Rise, PlayerTwo), (Assert.Single(_saved).Mix, _saved[0].UserId));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [Trait("Verifies", "BOARDS-004")]
    public async Task NobodyIsCountedFirstOnAMixWithOfficialBoards(MixEnum mix)
    {
        GivenPlayers(mix, PlayerOne);
        await Change(0, mix: mix);
        await Wake(30, mix: mix);
        await RunTheNight();

        Assert.DoesNotContain(_savedForEveryone, s => s.Mix == mix);
        _stored.Verify(s => s.GetChartFirsts(mix, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-015")]
    [Trait("Verifies", "NUMBERS-009")]
    public async Task TheNightlyRunCountsWhoIsFirstOnBothRiseMixesAndOneFailingDoesNotStopTheOther()
    {
        GivenChartFirsts(MixEnum.Rise, new ChartFirsts(PlayerOne, 4, 60, 900));
        GivenChartFirsts(MixEnum.RiseArcade, new ChartFirsts(PlayerTwo, 1, 9, 1));
        await RunTheNight();
        Assert.Equal(new[] { MixEnum.Rise, MixEnum.RiseArcade }, _savedForEveryone.Select(s => s.Mix));

        _savedForEveryone.Clear();
        _stored.Setup(s => s.GetChartFirsts(MixEnum.Rise, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("no answer"));
        await RunTheNight();

        Assert.Equal(MixEnum.RiseArcade, Assert.Single(_savedForEveryone).Mix);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public async Task HowManyPassedEachChartIsReadOnceForAWholeMixAndOnlyWhereItIsAFact()
    {
        var pass = new RecordedPhoenixScore(_chart.Id, 950_000, PhoenixPlate.FairGame, false, Start);
        foreach (var player in new[] { PlayerOne, PlayerTwo })
            _stored.Setup(s => s.GetStoredScores(It.IsAny<MixEnum>(), player, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new StoredScores(new[] { pass }, Array.Empty<ScoreJournalEntry>(),
                    Array.Empty<ScoreJournalEntry>(), Array.Empty<PassOutsidePlays>(), true));
        _stored.Setup(s => s.GetPublicPasses(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, int> { [_chart.Id] = 12 });
        foreach (var mix in MixesWithNumbers) GivenPlayers(mix, PlayerOne, PlayerTwo);

        await RunTheNight();

        var rarest = _saved.SelectMany(s => s.Numbers.Select(n => (s.Mix, s.UserId, Number: n)))
            .Where(n => n.Number.Kind == PlayerNumberKind.RarestPass).ToArray();
        Assert.Equal(new[]
        {
            (MixEnum.Phoenix, PlayerOne), (MixEnum.Phoenix, PlayerTwo), (MixEnum.Phoenix2, PlayerOne),
            (MixEnum.Phoenix2, PlayerTwo)
        }, rarest.Select(n => (n.Mix, n.UserId)));
        Assert.All(rarest, n => Assert.Equal((12, _chart.Id), (n.Number.Value, n.Number.ChartId)));
        _stored.Verify(s => s.GetPublicPasses(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public async Task AScoreOnRisePlacesEveryoneAgainOnceItsQuiet()
    {
        _stored.Setup(s => s.GetBestPlacements(MixEnum.Rise, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new ChartPlacement(PlayerOne, _chart.Id, 1, 7), new ChartPlacement(PlayerTwo, _chart.Id, 2, 7) });

        await Change(0, PlayerOne, MixEnum.Rise);
        await Wake(30, PlayerOne, MixEnum.Rise);
        await Change(60, PlayerOne, MixEnum.RiseArcade);
        await Wake(90, PlayerOne, MixEnum.RiseArcade);

        var placed = _savedForEveryone.SelectMany(s => s.Numbers.Select(n => (s.Mix, n.UserId, n.Number)))
            .Where(n => n.Number.Kind == PlayerNumberKind.BestChartPlacement);
        Assert.Equal(new[]
        {
            (MixEnum.Rise, PlayerOne, new PlayerNumber(PlayerNumberKind.BestChartPlacement, 1, 7, _chart.Id)),
            (MixEnum.Rise, PlayerTwo, new PlayerNumber(PlayerNumberKind.BestChartPlacement, 2, 7, _chart.Id))
        }, placed);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public async Task ThePadBestsAreTheirPhoenix2RecordsAndAreReadForRiseArcadeAlone()
    {
        _stored.Setup(s => s.GetStoredScores(It.IsAny<MixEnum>(), PlayerOne, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StoredScores(new[] { new RecordedPhoenixScore(_chart.Id, 960_000, null, false, Start) },
                Array.Empty<ScoreJournalEntry>(), Array.Empty<ScoreJournalEntry>(), Array.Empty<PassOutsidePlays>()));
        _scores.Setup(s => s.GetBestScores(MixEnum.Phoenix2, PlayerOne, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new RecordedPhoenixScore(_chart.Id, 930_667, null, false, Start) });
        foreach (var mix in MixesWithNumbers) GivenPlayers(mix, PlayerOne);

        await RunTheNight();

        var (arcade, above) = Assert.Single(_saved.SelectMany(s => s.Numbers.Select(n => (s.Mix, Number: n))),
            n => n.Number.Kind == PlayerNumberKind.PadAndKeyboard);
        Assert.Equal(MixEnum.RiseArcade, arcade);
        Assert.Equal((29_333, _chart.Id), (above.Value, above.ChartId));
        _scores.Verify(s => s.GetBestScores(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    public async Task TheNightlyRunWorksEveryoneOutOnTheFourMixesWithNumbers()
    {
        foreach (var mix in Enum.GetValues<MixEnum>()) GivenPlayers(mix, PlayerOne, PlayerTwo);

        await RunTheNight();

        Assert.Equal(MixesWithNumbers.SelectMany(mix => new[] { (mix, PlayerOne), (mix, PlayerTwo) }).Order(),
            _saved.Select(s => (s.Mix, s.UserId)).Order());
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    [Trait("Verifies", "BOARDS-016")]
    public async Task TheNightlyRunAlsoCountsWhoeverOnlyHasEntries()
    {
        var typedOnly = Guid.NewGuid();
        GivenPlays(typedOnly, 0);
        GivenAWeeklyEntry(typedOnly);
        _entries.Setup(e => e.GetPlayers(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { typedOnly });

        await RunTheNight();

        Assert.Equal((MixEnum.Phoenix2, typedOnly), (Assert.Single(_saved).Mix, _saved[0].UserId));
        Assert.True(Saved(PlayerNumberKind.WeeklyCharts) > 0);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    public async Task TheNightlyRunReadsTheEntriesOfFiftyPlayersTogetherAndAFailedReadCostsOnlyThoseFifty()
    {
        var players = Enumerable.Range(0, 120).Select(_ => Guid.NewGuid()).ToArray();
        foreach (var player in players)
        {
            GivenPlays(player, 1);
            GivenAWeeklyEntry(player);
        }

        GivenPlayers(MixEnum.Phoenix2, players);
        _entries.Setup(e => e.GetWeeklyEntries(MixEnum.Phoenix2,
                It.Is<IReadOnlyCollection<Guid>>(asked => asked.Contains(players[60])), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("no answer"));

        await RunTheNight();

        _entries.Verify(e => e.GetWeeklyEntries(MixEnum.Phoenix2, It.IsAny<IReadOnlyCollection<Guid>>(),
            It.IsAny<CancellationToken>()), Times.Exactly(3));
        Assert.Equal(players[..50].Concat(players[100..]), _saved.Select(s => s.UserId));
        Assert.All(_saved, s => Assert.True(s.Numbers.Single(n => n.Kind == PlayerNumberKind.WeeklyCharts).Value > 0));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    [Trait("Verifies", "BOARDS-019")]
    public async Task OnAMondayTheRunKeepsWhatItHasJustWorkedOutAndOneMixFailingDoesNotStopTheNext()
    {
        var monday = new DateOnly(2026, 12, 7);
        _clock.SetupGet(c => c.Now).Returns(new DateTimeOffset(2026, 12, 7, 5, 20, 0, TimeSpan.Zero));
        GivenPlayers(MixEnum.Phoenix, PlayerOne);
        GivenPlayers(MixEnum.Phoenix2, PlayerOne);
        GivenAWeeklyEntry(PlayerOne);
        _mondays.Setup(m => m.GetMonday(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("no answer"));

        await RunTheNight();

        var kept = _kept.Single(k => k.Mix == MixEnum.Phoenix2);
        Assert.Equal(monday, kept.Monday);
        Assert.Equal(new[] { new MondayFigure(PlayerOne, LeaderboardKind.WeeklyCharts, Saved(PlayerNumberKind.WeeklyCharts)) },
            kept.Figures);
        Assert.Equal(new[] { MixEnum.Phoenix2, MixEnum.Rise, MixEnum.RiseArcade }, _kept.Select(k => k.Mix));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    public async Task APlayerWhoFailsKeepsTheirLastNumbersAndTheRestAreStillDone()
    {
        GivenPlayers(MixEnum.Phoenix, PlayerOne, PlayerTwo);
        GivenPlayers(MixEnum.Phoenix2, PlayerOne);
        _stored.Setup(s => s.GetStoredScores(MixEnum.Phoenix, PlayerOne, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("one bad row"));

        await RunTheNight();

        Assert.Equal(new[] { (MixEnum.Phoenix, PlayerTwo), (MixEnum.Phoenix2, PlayerOne) },
            _saved.Select(s => (s.Mix, s.UserId)));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    public async Task APlayerWithNothingLeftLosesTheirNumbersEvenIfTheMessageWasLost()
    {
        var gone = Guid.NewGuid();
        GivenPlays(gone, 0);
        _numbers.Setup(n => n.GetPlayers(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { gone });

        await RunTheNight();

        Assert.Equal((MixEnum.Phoenix2, gone), (Assert.Single(_saved).Mix, _saved[0].UserId));
        Assert.Empty(_saved[0].Numbers);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    public async Task ACorrectedSongLengthShowsFromTheNextRun()
    {
        GivenPlayers(MixEnum.Phoenix2, PlayerOne);
        GivenPlays(PlayerOne, 10);
        GivenSongLength(TimeSpan.FromSeconds(110));
        await RunTheNight();
        var before = Saved(PlayerNumberKind.TimePlayed);

        GivenSongLength(TimeSpan.FromSeconds(120));
        await RunTheNight();

        Assert.Equal(100, Saved(PlayerNumberKind.TimePlayed) - before);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    public void TheNightlyRunIsAtTwentyPastFiveAndIsParkedWithTheOthers()
    {
        var host = SourceTree.ReadAllText("ScoreTracker/ScoreTracker/Program.cs");
        var jobs = host[host.IndexOf("var recurringJobs =", StringComparison.Ordinal)..];
        var listed = jobs[..jobs.IndexOf("};", StringComparison.Ordinal)];

        Assert.Matches(@"\(""rebuild-leaderboards"",\s+r => r\.PublishRebuildLeaderboards\(\),\s+""20 5 \* \* \*""\)",
            listed);
    }
}

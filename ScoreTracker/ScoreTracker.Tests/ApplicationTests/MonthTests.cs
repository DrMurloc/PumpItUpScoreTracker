using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using ScoreTracker.WeeklyChallenge.Application;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.WeeklyChallenge.Domain;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class MonthTests
{
    private static readonly DateTimeOffset OctobersLast = new(2026, 11, 2, 5, 0, 4, TimeSpan.Zero);
    private static readonly DateTimeOffset NovembersFirst = new(2026, 11, 9, 5, 0, 2, TimeSpan.Zero);
    private static readonly DateTimeOffset NovembersSecond = new(2026, 11, 16, 5, 0, 7, TimeSpan.Zero);
    private static readonly DateTimeOffset Thursday = new(2026, 11, 19, 20, 0, 0, TimeSpan.Zero);
    private static readonly Guid[] Players = Enumerable.Range(0, 9).Select(_ => Guid.NewGuid()).ToArray();
    private static readonly Guid Me = Players[4];

    private readonly List<WeeklyTournamentEntry> _live = [];
    private readonly Dictionary<DateTimeOffset, List<WeeklyTournamentEntry>> _finished = [];
    private readonly Mock<IWeeklyTournamentRepository> _weeks = new();
    private readonly Mock<IUserReader> _users = new();
    private readonly Mock<IChartRepository> _catalog = new();
    private readonly FinishedWeeks _memory = new(new MemoryCache(new MemoryCacheOptions()));

    private MixEnum _mix = MixEnum.Phoenix2;
    private Chart[] _charts = [];
    private AudienceBuilder _circle = new();
    private DateTimeOffset _now = Thursday;

    [Theory]
    [Trait("Verifies", "WEEKLY-014")]
    [Trait("Verifies", "WEEKPAGE-020")]
    [InlineData(MixEnum.Phoenix2, ChartType.Single, ChartType.Double, ChartType.CoOp)]
    [InlineData(MixEnum.Phoenix, ChartType.Single, ChartType.Double, ChartType.CoOp)]
    [InlineData(MixEnum.Rise, ChartType.Single, ChartType.HalfDouble)]
    [InlineData(MixEnum.RiseArcade, ChartType.Single, ChartType.Double)]
    public async Task EveryPlaceTotalAndLevelIsTheOneTodaysPageShowsForTheSameWeek(MixEnum mix, params ChartType[] types)
    {
        On(mix);
        PlayEverything();

        foreach (var week in new DateTimeOffset?[] { null, NovembersSecond, NovembersFirst, OctobersLast })
        {
            var month = (await WeekAsync(week)).Month;

            Assert.Equal([null, .. types], month.Boards.Select(board => board.Type));
            foreach (var board in month.Boards)
            {
                var today = await TodaysAsync(week, board.Type);
                Assert.Equal((week, today.WeekInMonth, today.CountedPerPlayer), (week, month.Weeks, month.Counts));
                Assert.Equal(today.Rows.Select(row => (row.Place, row.Player!.Id, row.Total, row.CompetitiveLevel)), board.Rows.Select(row => (row.Place, row.UserId, row.Total, row.CompetitiveLevel)));
                Assert.Equal(today.Rows.SelectMany(row => row.AllCounted), board.Rows.SelectMany(row => row.Counted));
                Assert.NotEmpty(board.Rows);
            }
        }
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-014")]
    public async Task TheLiveWeekCountsInTheMonthOfTheDayItIsReadIn()
    {
        On(MixEnum.Phoenix2);
        PlayEverything();
        _now = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

        var (december, november) = ((await WeekAsync(null)).Month, (await WeekAsync(NovembersSecond)).Month);

        Assert.Equal((1, 4, true), (december.Weeks, december.Counts, december.IsRunning));
        Assert.Equal((2, 8, false), (november.Weeks, november.Counts, november.IsRunning));
        Assert.All(december.Boards.SelectMany(board => board.Rows), row => Assert.True(row.Counted.Count <= 4));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-016")]
    public async Task ANewEntryIsOnTheRunningMonthsBoardsAtOnceAlsoOnAWeekThatHasFinished()
    {
        On(MixEnum.Phoenix2);
        Finish(NovembersSecond, _charts[0], (Players[0], 990_000));

        foreach (var week in new DateTimeOffset?[] { null, NovembersSecond }) Assert.Equal([Players[0]], Combined(await WeekAsync(week)));
        _live.Add(Entry(Me, _charts[1], 995_000));
        foreach (var week in new DateTimeOffset?[] { null, NovembersSecond }) Assert.Equal(2, Combined(await WeekAsync(week)).Count());

        _live.Add(Entry(Players[1], _charts[1], 940_000));
        foreach (var week in new DateTimeOffset?[] { null, NovembersSecond }) Assert.Equal(3, Combined(await WeekAsync(week)).Count());
        _weeks.Verify(weeks => weeks.GetPastEntriesByWeek(MixEnum.Phoenix2, It.IsAny<IReadOnlyCollection<DateTimeOffset>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-012")]
    public async Task AMonthThatIsOverIsReadOnceForEverybodyAndItsBoardsNeverCountTheLiveWeek()
    {
        On(MixEnum.Phoenix2);
        PlayEverything();
        var first = await WeekAsync(OctobersLast);
        foreach (var mock in new Mock[] { _weeks, _users }) mock.Invocations.Clear();

        var again = await WeekAsync(OctobersLast);

        Assert.Same(first.Month, again.Month);
        Assert.Empty(_weeks.Invocations);
        Assert.Empty(_users.Invocations);
        Assert.Equal((1, 4, false), (again.Month.Weeks, again.Month.Counts, again.Month.IsRunning));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-020")]
    [Trait("Verifies", "WEEKPAGE-012")]
    public async Task AGroupsBoardsHaveItsPlayersAndYouPlacedAmongThemselvesWithTheTotalsEverybodySees()
    {
        On(MixEnum.Phoenix2);
        for (var at = 0; at < Players.Length; at++) Finish(NovembersFirst, _charts[0], (Players[at], 990_000 - at * 10_000));
        _circle.WithRivals(Players[1], Players[7]).WithCommunity("Example Crew", Players[8]);

        var week = await WeekAsync(null);

        var (everybody, rivals, crew) = (week.Month.Boards[0], week.Groups[0].Month[0], week.Groups[1].Month[0]);
        Assert.Equal([(1, Players[1]), (2, Me), (3, Players[7])], rivals.Rows.Select(row => (row.Place, row.UserId)));
        Assert.Equal([(1, Me), (2, Players[8])], crew.Rows.Select(row => (row.Place, row.UserId)));
        Assert.Equal(rivals.Rows.Select(row => row.Total), new[] { 1, 4, 7 }.Select(at => everybody.Rows[at].Total));
        Assert.Equal(everybody.Rows.Select(row => row.Place), Enumerable.Range(1, 9));
        Assert.Equal(new[] { Players[1], Players[7], Players[8] }.Order(), week.Known.Keys.Order());
        Assert.All(week.Groups, group => Assert.Equal(week.Month.Boards.Select(board => board.Type), group.Month.Select(board => board.Type)));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-010")]
    public async Task BeforeTheWeeksChartsAreDrawnThereIsNoMonth()
    {
        On(MixEnum.Phoenix2);
        PlayEverything();
        _weeks.Setup(weeks => weeks.GetWeeklyCharts(_mix, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        Assert.Empty((await Handler().Handle(new GetWeekQuery(_mix, Me), CancellationToken.None)).Month.Boards);
    }

    private static IEnumerable<Guid> Combined(WeekView week) => week.Month.Boards[0].Rows.Select(row => row.UserId);

    private void On(MixEnum mix)
    {
        _mix = mix;
        var categories = ChartTypeCategories.CategoriesFor(mix).ToHashSet();
        _charts = new[] { (ChartTypeCategory.Single, 20), (ChartTypeCategory.Double, 21), (ChartTypeCategory.Single, 18), (ChartTypeCategory.Double, 17), (ChartTypeCategory.Single, 23), (ChartTypeCategory.Double, 19), (ChartTypeCategory.CoOp, 3), (ChartTypeCategory.CoOp, 2) }
            .Where(chart => categories.Contains(chart.Item1)).Select(chart => new ChartBuilder().WithType(chart.Item1.TypeOn(mix)).WithLevel(chart.Item2).WithMix(mix).Build()).ToArray();
    }

    private void PlayEverything()
    {
        for (var player = 0; player < Players.Length; player++)
            for (var chart = 0; chart < _charts.Length; chart++)
                foreach (var (week, at) in new DateTimeOffset?[] { null, NovembersSecond, NovembersFirst, OctobersLast }.Select((week, at) => (week, at)))
                {
                    if ((player + chart + at) % 4 == 0) continue;
                    var entry = Entry(Players[player], _charts[chart], 998_000 - (player * 17_389 + chart * 5_003 + at * 911) % 120_000, (player + 2 * chart + at) % 7 == 0, (player + chart) % 5 == 0 ? null : PhoenixPlate.MarvelousGame, 15 + player + chart * .01 + at * .1);
                    if (week is { } finished) Week(finished).Add(entry);
                    else _live.Add(entry);
                }
    }

    private void Finish(DateTimeOffset week, Chart chart, (Guid Player, int Score) entry) => Week(week).Add(Entry(entry.Player, chart, entry.Score));

    private List<WeeklyTournamentEntry> Week(DateTimeOffset week) => _finished.TryGetValue(week, out var entries) ? entries : _finished[week] = [];

    private static WeeklyTournamentEntry Entry(Guid player, Chart chart, int score, bool isBroken = false, PhoenixPlate? plate = PhoenixPlate.SuperbGame, double level = 20) => new(player, chart.Id, score, isBroken ? null : plate, isBroken, null, level);

    private GetWeekHandler Handler() => new(_weeks.Object, Mock.Of<IDailyStepRepository>(), _catalog.Object, _users.Object, Mock.Of<IPlayerStatsReader>(), _circle.BuildReader(), Mock.Of<IScoreReader>(), _memory, new MemoryCache(new MemoryCacheOptions()), FakeDateTime.At(_now).Object);

    private Task<WeekView> WeekAsync(DateTimeOffset? week)
    {
        Setup();
        return Handler().Handle(new GetWeekQuery(_mix, Me, week is { } finished ? DateOnly.FromDateTime(finished.UtcDateTime) : null), CancellationToken.None);
    }

    private Task<MonthlyLeaderboardView> TodaysAsync(DateTimeOffset? week, ChartType? type)
    {
        return new WeeklyTournamentSaga(_catalog.Object, _weeks.Object, Mock.Of<IPlayerStatsReader>(), NullLogger<WeeklyTournamentSaga>.Instance, _users.Object, Mock.Of<IBus>(), FakeDateTime.At(_now).Object, Mock.Of<IRandomNumberGenerator>(),
            new MemoryCache(new MemoryCacheOptions()), _memory).Handle(new GetMonthlyLeaderboardQuery(_mix, week, type), CancellationToken.None);
    }

    private void Setup()
    {
        _weeks.HasFinished(_mix, _finished.Select(week => (week.Key, week.Value.ToArray())).ToArray());
        _weeks.Setup(weeks => weeks.GetPastEntries(_mix, It.IsAny<IReadOnlyCollection<DateTimeOffset>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IReadOnlyCollection<DateTimeOffset> dates, CancellationToken _) => dates.SelectMany(week => _finished[week]).ToArray());
        _weeks.Setup(weeks => weeks.GetWeeklyCharts(_mix, It.IsAny<CancellationToken>())).ReturnsAsync(_charts.Select(chart => new WeeklyTournamentChart(chart.Id, NovembersSecond.AddDays(7))).ToArray());
        _weeks.Setup(weeks => weeks.GetEntries(_mix, null, It.IsAny<CancellationToken>())).ReturnsAsync(() => _live.ToArray());
        _weeks.Setup(weeks => weeks.GetEntriesWithSources(_mix, null, It.IsAny<CancellationToken>())).ReturnsAsync(() => _live.Select(entry => (entry, ChallengeEntrySource.Official)).ToArray());
        _users.Setup(users => users.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) => ids.Select(id => new UserBuilder().WithId(id).Build()).ToArray());
        _catalog.Setup(charts => charts.GetCharts(_mix, It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, DifficultyLevel? _, ChartType? _, IEnumerable<Guid>? ids, CancellationToken _) => _charts.Where(chart => ids!.Contains(chart.Id)).ToArray());
    }
}

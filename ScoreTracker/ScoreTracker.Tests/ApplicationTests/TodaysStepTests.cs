using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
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

public sealed class TodaysStepTests
{
    private static readonly DateTimeOffset Today = new(2026, 11, 26, 5, 0, 7, TimeSpan.Zero);
    private static readonly Guid Me = Guid.NewGuid();
    private static readonly Chart Weekly = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).WithMix(MixEnum.Phoenix2).Build();
    private static readonly Chart Daily = new ChartBuilder().WithType(ChartType.Single).WithLevel(9).WithMix(MixEnum.Phoenix2).Build();

    private readonly List<DailyStepEntry> _entries = [];
    private readonly Mock<IWeeklyTournamentRepository> _weeks = new();
    private readonly Mock<IDailyStepRepository> _steps = new();
    private readonly Mock<IUserReader> _users = new();
    private readonly Mock<IPlayerStatsReader> _stats = new();

    [Fact]
    [Trait("Verifies", "WEEKPAGE-008")]
    [Trait("Verifies", "DAILY-005")]
    public async Task EverybodyWhoPlacesIsOnItWithoutTheHourAndABrokenRunStandsByItsScore()
    {
        var (first, broken, last) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Enter(last, 940_000, source: ChallengeEntrySource.Manual);
        Enter(broken, 960_000, isBroken: true);
        Enter(first, 990_000);

        var step = (await OpenAsync(null, isLimbo: false))!;

        Assert.Equal(new[] { (1, first, true), (2, broken, true), (3, last, false) }, step.Board.Rows.Select(row => (row.Place, row.UserId, row.IsImported)));
        Assert.All(step.Board.Rows, row => Assert.Null(row.ScoreSetAt));
        Assert.All(step.Board.Rows, row => Assert.NotNull(row.Player));
        Assert.Equal((Daily, false, Today.AddDays(1)), (step.Board.Chart, step.IsLimbo, step.EndsAt));
        Assert.Empty(step.YourLast);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-008")]
    [Trait("Verifies", "WEEKPAGE-006")]
    [InlineData(625_400, 2, 1, 15_401, null)]
    [InlineData(702_500, 4, 3, 12_501, null)]
    [InlineData(598_300, 1, null, null, 11_700)]
    [InlineData(610_000, 1, null, null, null)]
    public async Task OnLimboDayTheLowestPassIsFirstAndYourRowCountsThePointsFewerItTakes(int yours, int place, int? next, int? points, int? firstBy)
    {
        Enter(Guid.NewGuid(), 610_000);
        if (place > 2) Enter(Guid.NewGuid(), 650_000);
        Enter(Guid.NewGuid(), 690_000);
        Enter(Guid.NewGuid(), 600_000, isBroken: true);
        Enter(Me, yours);

        var board = (await OpenAsync(Me, isLimbo: true))!.Board;

        Assert.Equal(new WeekStanding(place, next is { } above ? new NextPlace(above, points!.Value) : null, firstBy), board.Yours);
        Assert.Equal(board.Rows.Select(row => (int)row.Score).Order(), board.Rows.Select(row => (int)row.Score));
        Assert.DoesNotContain(board.Rows, row => row.IsBroken);
    }

    [Fact]
    [Trait("Verifies", "DAILY-005")]
    public async Task OnLimboDayABrokenRunOfYoursIsNotOnTheBoard()
    {
        Enter(Guid.NewGuid(), 690_000);
        Enter(Me, 600_000, isBroken: true);

        var board = (await OpenAsync(Me, isLimbo: true))!.Board;

        Assert.Null(board.Yours);
        Assert.Single(board.Rows);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-008")]
    public async Task YourLastFourteenComeWithTheirChartsAndNobodyElsesAreAsked()
    {
        var last = new DailyStepHistoryRecord(Today.AddDays(-24), Weekly.Id, false, 2, 5, 973_300, PhoenixPlate.MarvelousGame, false);
        _steps.Setup(steps => steps.GetUserHistory(MixEnum.Phoenix2, Me, 14, It.IsAny<CancellationToken>())).ReturnsAsync([last]);

        Assert.Equal(new[] { new PastStep(Weekly, last) }, (await OpenAsync(Me, isLimbo: false))!.YourLast);

        _steps.Invocations.Clear();
        Assert.Empty((await OpenAsync(null, isLimbo: false))!.YourLast);
        Assert.DoesNotContain(_steps.Invocations, asked => asked.Method.Name == nameof(IDailyStepRepository.GetUserHistory));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-008")]
    [Trait("Verifies", "WEEKPAGE-004")]
    public async Task OnADayWithoutAChartThereIsNoneAndThePageNeverOpensOnItByItself()
    {
        Assert.Null(await OpenAsync(Me, isLimbo: null));

        Enter(Guid.NewGuid(), 990_000);
        await OpenAsync(null, isLimbo: false);
        Assert.Equal((Weekly.Id, 1), (_week!.OpensOn, _week.Boards.Count));
    }

    [Fact]
    public async Task ThePlayersOfTheWeekAndOfTheDayComeWithOneQuestion()
    {
        var (both, daily) = (Guid.NewGuid(), Guid.NewGuid());
        _weeks.Setup(weeks => weeks.GetEntriesWithSources(MixEnum.Phoenix2, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([(new WeeklyTournamentEntry(both, Weekly.Id, 980_000, null, false, null, 20), ChallengeEntrySource.Official)]);
        Enter(both, 990_000);
        Enter(daily, 980_000);

        await OpenAsync(null, isLimbo: false);

        Assert.Equal(new[] { both, daily }, (IEnumerable<Guid>)Assert.Single(_users.Invocations).Arguments[0]);
    }

    private WeekView? _week;

    private void Enter(Guid player, int score, bool isBroken = false, ChallengeEntrySource source = ChallengeEntrySource.Official)
    {
        _entries.Add(new DailyStepEntry(player, Daily.Id, score, isBroken ? null : PhoenixPlate.RoughGame, isBroken, 20, source));
    }

    private async Task<TodaysStep?> OpenAsync(Guid? reader, bool? isLimbo)
    {
        _weeks.Setup(weeks => weeks.GetWeeklyCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync([new WeeklyTournamentChart(Weekly.Id, Today.AddDays(4))]);
        _steps.Setup(steps => steps.GetCurrentChart(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(isLimbo is { } limbo ? new DailyStepBoard(Daily.Id, Today, limbo, Today.AddDays(1)) : null);
        _steps.Setup(steps => steps.GetEntries(MixEnum.Phoenix2, Daily.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_entries.ToArray());
        _users.Setup(users => users.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) => ids.Select(id => new UserBuilder().WithId(id).Build()).ToArray());
        _stats.Setup(stats => stats.GetStats(MixEnum.Phoenix2, Me, It.IsAny<CancellationToken>())).ReturnsAsync(new PlayerStatsRecordBuilder().WithUserId(Me).Build());
        var charts = new Mock<IChartRepository>();
        charts.Setup(each => each.GetCharts(MixEnum.Phoenix2, It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, DifficultyLevel? _, ChartType? _, IEnumerable<Guid>? ids, CancellationToken _) => new[] { Weekly, Daily }.Where(chart => ids!.Contains(chart.Id)).ToArray());
        _week = await new GetWeekHandler(_weeks.Object, _steps.Object, charts.Object, _users.Object, _stats.Object, AudienceBuilder.NobodyKnowsAnybody, Mock.Of<IScoreReader>(), new FinishedWeeks(new MemoryCache(new MemoryCacheOptions())), new MemoryCache(new MemoryCacheOptions()), FakeDateTime.At(Today).Object)
            .Handle(new GetWeekQuery(MixEnum.Phoenix2, reader), CancellationToken.None);
        return _week.Daily;
    }
}

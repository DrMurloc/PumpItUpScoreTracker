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

public sealed class GetWeekHandlerTests
{
    private static readonly DateTimeOffset WeekEnd = new(2026, 11, 30, 5, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Thursday = new(2026, 11, 26, 20, 30, 0, TimeSpan.Zero);
    private static readonly Guid Me = Guid.NewGuid();

    private static readonly Chart S21 = On(ChartType.Single, 21);
    private static readonly Chart D21 = On(ChartType.Double, 21);
    private static readonly Chart S18 = On(ChartType.Single, 18);
    private static readonly Chart CoOp2 = On(ChartType.CoOp, 2);

    private readonly List<(WeeklyTournamentEntry Entry, ChallengeEntrySource Source)> _entries = [];
    private readonly Mock<IWeeklyTournamentRepository> _weeks = new();
    private readonly Mock<IDailyStepRepository> _steps = new();
    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<IUserReader> _users = new();
    private readonly Mock<IPlayerStatsReader> _stats = new();

    [Fact]
    [Trait("Verifies", "WEEKPAGE-003")]
    [Trait("Verifies", "WEEKLY-004")]
    public async Task EveryChartOfTheWeekHasItsWholeBoardInTheWeeksOrder()
    {
        for (var score = 0; score < 19; score++) Enter(S21, Guid.NewGuid(), 990_000 - score);

        var week = await WeekAsync(null, S18, CoOp2, D21, S21);

        Assert.Equal(new[] { S21, D21, S18, CoOp2 }, week.Boards.Select(board => board.Chart));
        Assert.Equal(new[] { 19, 0, 0, 0 }, week.Boards.Select(board => board.Rows.Count));
        Assert.Equal(WeekEnd, week.EndsAt);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-009")]
    [Trait("Verifies", "WEEKPAGE-001")]
    public async Task OneOrderByScoreInWhichABrokenRunStandsWhereItsScoreDoesAndSharesAPlaceWithAPass()
    {
        var (first, broken, pass, last) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Enter(S21, last, 940_000);
        Enter(S21, broken, 960_000, isBroken: true);
        Enter(S21, first, 990_000);
        Enter(S21, pass, 960_000);

        var rows = (await WeekAsync(null, S21)).Boards.Single().Rows;

        Assert.Equal(new[] { 1, 2, 2, 4 }, rows.Select(row => row.Place));
        Assert.Equal(new[] { first, broken, pass, last }, rows.Select(row => row.UserId));
        Assert.Equal(new[] { broken }, rows.Where(row => row.IsBroken).Select(row => row.UserId));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-001")]
    public async Task ARowSaysWhoItIsWhenItsScoreCameInAndWhetherItWasImported()
    {
        var (imported, typed, posted, gone) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Enter(S21, imported, 990_000, Thursday);
        Enter(S21, typed, 980_000, source: ChallengeEntrySource.Manual);
        Enter(S21, posted, 970_000, source: ChallengeEntrySource.Tool);
        Enter(S21, gone, 960_000);
        KnowEverybodyBut(gone);

        var rows = (await WeekAsync(null, S21)).Boards.Single().Rows;

        Assert.Equal(new[] { true, false, false, true }, rows.Select(row => row.IsImported));
        Assert.Equal(new DateTimeOffset?[] { Thursday, null, null, null }, rows.Select(row => row.ScoreSetAt));
        Assert.Equal(new[] { imported, typed, posted }, rows.Take(3).Select(row => row.Player!.Id));
        Assert.Null(rows[3].Player);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-006")]
    [InlineData(963_846, 7, 6, 4_848, null, 968_693, 968_694, 968_695, 968_696, 968_697, 990_000, 900_000)]
    [InlineData(996_000, 1, null, null, 32_858, 963_142, 950_000)]
    [InlineData(996_000, 1, null, null, null, 996_000, 963_142)]
    [InlineData(996_000, 1, null, null, null)]
    [InlineData(960_000, 3, 1, 30_001, null, 990_000, 990_000, 960_000)]
    public async Task YourRowSaysWhatStandingAboveTheNextPlaceTakesOrHowFarAheadYouAre(int yours, int place, int? next, int? points, int? firstBy,
        params int[] others)
    {
        foreach (var score in others) Enter(S21, Guid.NewGuid(), score);
        Enter(S21, Me, yours);

        var standing = (await WeekAsync(Me, S21, D21)).Boards[0].Yours;

        Assert.Equal(new WeekStanding(place, next is { } above ? new NextPlace(above, points!.Value) : null, firstBy), standing);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-006")]
    public async Task NobodyHasAStandingOnABoardTheyAreNotOnOrSignedOut()
    {
        Enter(S21, Me, 990_000);
        Enter(D21, Guid.NewGuid(), 990_000);

        Assert.Null((await WeekAsync(Me, S21, D21)).Boards[1].Yours);
        Assert.Null((await WeekAsync(null, S21, D21)).Boards[0].Yours);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-004")]
    public async Task SignedInItOpensOnTheNewestEntryOfAnybodyElseOnAChartThatSuitsYou()
    {
        LevelsAre(singles: 21.4, doubles: 15);
        Enter(S21, Guid.NewGuid(), 990_000, Thursday.AddHours(-3));
        Enter(CoOp2, Guid.NewGuid(), 990_000, Thursday.AddHours(-2));
        Enter(CoOp2, Me, 980_000, Thursday);
        Enter(S21, Me, 980_000, Thursday);
        Enter(D21, Guid.NewGuid(), 990_000, Thursday.AddHours(-1));

        Assert.Equal(CoOp2.Id, (await WeekAsync(Me, S21, D21, S18, CoOp2)).OpensOn);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-004")]
    public async Task SignedOutItOpensOnTheNewestEntryOfAll()
    {
        Enter(S21, Guid.NewGuid(), 990_000, Thursday);
        Enter(D21, Guid.NewGuid(), 990_000, Thursday.AddMinutes(1));

        Assert.Equal(D21.Id, (await WeekAsync(null, S21, D21)).OpensOn);
        _stats.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-004")]
    public async Task OfThreeFromTheSameImportTheOneThatSuitsYouOpens()
    {
        LevelsAre(singles: 18.6, doubles: 18.6);
        var importer = Guid.NewGuid();
        foreach (var chart in new[] { S21, D21, S18 }) Enter(chart, importer, 990_000, Thursday);

        Assert.Equal(S18.Id, (await WeekAsync(Me, S21, D21, S18)).OpensOn);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-004")]
    public async Task AnEntryWhoseMomentIsNotKnownCountsAsTheOldest()
    {
        Enter(S21, Guid.NewGuid(), 990_000);
        Enter(S18, Guid.NewGuid(), 990_000, Thursday);

        Assert.Equal(S18.Id, (await WeekAsync(null, S21, D21, S18)).OpensOn);

        _entries.RemoveAt(1);
        Enter(D21, Guid.NewGuid(), 990_000);
        Assert.Equal(S21.Id, (await WeekAsync(null, S18, D21, S21)).OpensOn);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-004")]
    [InlineData(18.6, 15.0, ChartType.Single, 18)]
    [InlineData(12.0, 12.0, ChartType.CoOp, 2)]
    [InlineData(9.9, 18.0, ChartType.Single, 21)]
    public async Task EarlyOnMondayTheFirstChartThatSuitsYouOpens(double singles, double doubles, ChartType type, int level)
    {
        LevelsAre(singles, doubles);
        Enter(S21, Me, 900_000, Thursday);

        var week = await WeekAsync(Me, S21, D21, S18, CoOp2);

        var opens = week.Boards.Single(board => board.Chart.Id == week.OpensOn).Chart;
        Assert.Equal((type, level), (opens.Type, (int)opens.Level));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-004")]
    public async Task WithNothingThatSuitsYouTheFirstChartOpens()
    {
        LevelsAre(singles: 12, doubles: 12);

        Assert.Equal(S21.Id, (await WeekAsync(Me, S18, D21, S21)).OpensOn);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-010")]
    public async Task BeforeTheFirstDrawThereIsNoBoardNothingElseIsAskedAndTheFinishedWeeksAreStillThere()
    {
        var (first, second) = (WeekEnd.AddDays(-14), WeekEnd.AddDays(-7));
        _weeks.Setup(weeks => weeks.GetPastDates(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync([first, second]);

        var week = await WeekAsync(Me);

        Assert.Empty(week.Boards);
        Assert.Null(week.EndsAt);
        Assert.Null(week.OpensOn);
        Assert.Null(week.Daily);
        Assert.Equal(new[] { second, first }, week.FinishedWeeks);
        _weeks.Verify(weeks => weeks.GetPastDates(MixEnum.Phoenix2, It.IsAny<CancellationToken>()), Times.Once);
        _weeks.Verify(weeks => weeks.GetWeeklyCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>()), Times.Once);
        _weeks.VerifyNoOtherCalls();
        _users.VerifyNoOtherCalls();
        _steps.VerifyNoOtherCalls();
    }

    private static Chart On(ChartType type, int level)
    {
        return new ChartBuilder().WithType(type).WithLevel(level).WithMix(MixEnum.Phoenix2).Build();
    }

    private void Enter(Chart chart, Guid player, int score, DateTimeOffset? at = null, bool isBroken = false,
        ChallengeEntrySource source = ChallengeEntrySource.Official)
    {
        _entries.Add((new WeeklyTournamentEntry(player, chart.Id, score, isBroken ? null : PhoenixPlate.SuperbGame, isBroken, null, 20, at), source));
    }

    private void KnowEverybodyBut(params Guid[] gone)
    {
        _users.Setup(users => users.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) => ids.Except(gone).Select(id => new UserBuilder().WithId(id).Build()).ToArray());
    }

    private void LevelsAre(double singles, double doubles)
    {
        _stats.Setup(stats => stats.GetStats(MixEnum.Phoenix2, Me, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerStatsRecordBuilder().WithUserId(Me).WithCompetitiveLevels(0, singles, doubles).Build());
    }

    private Task<WeekView> WeekAsync(Guid? reader, params Chart[] drawn)
    {
        if (_users.Setups.Count == 0) KnowEverybodyBut();
        if (_stats.Setups.Count == 0 && reader != null) LevelsAre(20, 20);
        _weeks.Setup(weeks => weeks.GetWeeklyCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(drawn.Select(chart => new WeeklyTournamentChart(chart.Id, WeekEnd)).ToArray());
        _weeks.Setup(weeks => weeks.GetEntriesWithSources(MixEnum.Phoenix2, null, It.IsAny<CancellationToken>())).ReturnsAsync(_entries.ToArray());
        _charts.Setup(charts => charts.GetCharts(MixEnum.Phoenix2, It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, DifficultyLevel? _, ChartType? _, IEnumerable<Guid>? ids, CancellationToken _) => drawn.Where(chart => ids!.Contains(chart.Id)).ToArray());
        return new GetWeekHandler(_weeks.Object, _steps.Object, _charts.Object, _users.Object, _stats.Object, AudienceBuilder.NobodyKnowsAnybody, Mock.Of<IScoreReader>(), new FinishedWeeks(new MemoryCache(new MemoryCacheOptions())), new MemoryCache(new MemoryCacheOptions()), FakeDateTime.At(Thursday).Object).Handle(new GetWeekQuery(MixEnum.Phoenix2, reader), CancellationToken.None);
    }
}

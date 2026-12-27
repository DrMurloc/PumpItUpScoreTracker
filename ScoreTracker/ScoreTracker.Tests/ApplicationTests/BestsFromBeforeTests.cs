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

public sealed class BestsFromBeforeTests
{
    private const string Peru = "Peru";

    private static readonly DateTimeOffset WeekEnd = new(2026, 11, 30, 5, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset WeekBegan = WeekEnd.AddDays(-7);
    private static readonly DateTimeOffset LastWeek = WeekBegan.AddSeconds(6);
    private static readonly (Guid Me, Guid Rival, Guid Clubmate, Guid Countryman, Guid Hidden, Guid Stranger) P = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    private static readonly Chart D25 = On(ChartType.Double, 25);
    private static readonly Chart S21 = On(ChartType.Single, 21);
    private static readonly Chart D20 = On(ChartType.Double, 20);
    private static readonly Chart Daily = On(ChartType.Single, 17);

    private static readonly Guid[] InPeru = [P.Me, P.Countryman, P.Hidden];

    private readonly List<WeeklyTournamentEntry> _entries = [];
    private readonly List<UserPhoenixScore> _bests = [];
    private readonly Dictionary<Guid, int> _playersWithAScore = [];
    private readonly Mock<IScoreReader> _scores = new();
    private readonly Mock<IUserReader> _users = new();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());

    private AudienceBuilder _circle = new AudienceBuilder().WithRivals(P.Rival).WithCommunity("Example Crew", P.Clubmate);

    [Fact]
    [Trait("Verifies", "WEEKPAGE-015")]
    public async Task UnderABoardWithThreeEntriesStandTheBestsOfPeopleYouKnowAndYoursHighestFirstAndUnderFourNone()
    {
        foreach (var player in new[] { P.Me, P.Rival, P.Clubmate, P.Countryman }) Passed(D25, player, 950_000 + 1_000 * Array.IndexOf(InPeru, player));
        Passed(D25, P.Stranger, 999_000);
        for (var at = 0; at < 3; at++) Enter(D25, Guid.NewGuid(), 990_000 - at);

        var board = (await WeekAsync()).Boards[0];
        Assert.Equal(new[] { P.Countryman, P.Me, P.Rival, P.Clubmate }, board.Before.Select(best => best.Player.Id));
        Assert.Equal((951_000, WeekBegan.AddDays(-40)), ((int)board.Before[0].Score, board.Before[0].SetAt));

        Enter(D25, Guid.NewGuid(), 980_000);
        Assert.Empty((await WeekAsync()).Boards[0].Before);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-015")]
    [Trait("Verifies", "VISIBLE-002")]
    public async Task APrivatePlayerWhoSharesOnlyYourCountryIsNowhereInTheAnswerAndNobodyEvenAsksForTheirScores()
    {
        Passed(D25, P.Hidden, 990_000);
        Passed(D25, P.Countryman, 980_000);
        Enter(S21, P.Hidden, 990_000);

        var week = await WeekAsync();

        Assert.All(week.Groups.SelectMany(group => group.Boards).Concat(week.Boards), board => Assert.DoesNotContain(board.Before, best => best.Player.Id == P.Hidden));
        Assert.DoesNotContain(P.Hidden, week.Known.Keys);
        Assert.Equal(new[] { P.Countryman }, week.Boards[0].Before.Select(best => best.Player.Id));
        _scores.Verify(scores => scores.GetPlayerScores(It.IsAny<MixEnum>(), It.Is<IEnumerable<Guid>>(asked => asked.Contains(P.Hidden) || asked.Contains(P.Stranger)), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-015")]
    [Trait("Verifies", "VISIBLE-002")]
    public async Task APrivateRivalAndAPrivatePlayerOfYourCommunityAreAmongThem()
    {
        _circle = new AudienceBuilder().WithRivals(P.Hidden).WithCommunity("Example Crew", P.Stranger);
        Passed(D25, P.Hidden, 990_000);
        Passed(D25, P.Stranger, 980_000);

        Assert.Equal(new[] { P.Hidden, P.Stranger }, (await WeekAsync()).Boards[0].Before.Select(best => best.Player.Id));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-015")]
    public async Task ABestThatWasSetSinceTheWeekBeganIsNotAmongThemNorIsAnybodyWhoIsOnTheBoard()
    {
        Passed(D25, P.Rival, 990_000, WeekBegan);
        Passed(D25, P.Clubmate, 980_000, WeekBegan.AddSeconds(-1));
        Passed(D25, P.Countryman, 970_000);
        Enter(D25, P.Countryman, 930_000, isBroken: true);

        var week = await WeekAsync();

        Assert.Equal(new[] { P.Clubmate }, week.Boards[0].Before.Select(best => best.Player.Id));
        Assert.Empty(In(week, WeekCrowd.Country)[0].Before);
        Assert.Empty(In(week, WeekCrowd.Rivals)[0].Before);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-015")]
    public async Task AGroupHasItsOwnWhereItsOwnBoardIsThinHoweverManyEverybodyIs()
    {
        for (var at = 0; at < 19; at++) Enter(S21, Guid.NewGuid(), 990_000 - at);
        Enter(S21, P.Clubmate, 960_000);
        Passed(S21, P.Rival, 940_000);
        Passed(S21, P.Countryman, 950_000);
        Passed(S21, P.Me, 930_000);

        var week = await WeekAsync();

        Assert.Empty(week.Boards[1].Before);
        Assert.Equal(new[] { P.Rival, P.Me }, In(week, WeekCrowd.Rivals)[1].Before.Select(best => best.Player.Id));
        Assert.Equal(new[] { P.Me }, In(week, WeekCrowd.Community)[1].Before.Select(best => best.Player.Id));
        Assert.Equal(new[] { P.Countryman, P.Me }, In(week, WeekCrowd.Country)[1].Before.Select(best => best.Player.Id));
        Assert.Equal(new[] { P.Countryman, P.Rival, P.Me }, In(week, WeekCrowd.Known)[1].Before.Select(best => best.Player.Id));
        Assert.Equal(new[] { P.Clubmate, P.Countryman, P.Rival }.Order(), week.Known.Keys.Order());
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-016")]
    public async Task YourBestSaysWhereItWouldStandAmongTheGroupThatIsPickedAndATieSharesThePlace()
    {
        Passed(S21, P.Me, 969_966);
        Enter(S21, P.Stranger, 990_000);
        Enter(S21, P.Rival, 980_000);
        Enter(S21, P.Clubmate, 969_966, isBroken: true);
        Enter(S21, P.Countryman, 950_000);

        var week = await WeekAsync();

        Assert.Equal(new BestStanding(969_966, 3, true), week.Boards[1].YourBest);
        Assert.Equal(new[] { 2, 1, 1, 2 }, week.Groups.Select(group => group.Boards[1].YourBest!.Place));
        Assert.Null(week.Boards[0].YourBest);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-016")]
    public async Task OnABoardYouAreOnNothingIsSaidOfYourBestAndOnAChartOutOfYourReachOnlyItsOwnBoardSaysIt()
    {
        Passed(S21, P.Me, 990_000);
        Enter(S21, P.Me, 940_000);
        Passed(D25, P.Me, 930_000);
        Passed(D20, P.Me, 930_000, WeekBegan.AddDays(1));

        var boards = (await WeekAsync(singles: 21, doubles: 19)).Boards;

        Assert.Equal(new[] { null, null, new BestStanding(930_000, 1, true) }, boards.Select(board => board.YourBest is { ChartSuitsYou: false } ? null : board.YourBest));
        Assert.Equal(new BestStanding(930_000, 1, false), boards[0].YourBest);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-015")]
    public async Task WithNobodyOnItAndNoBestOfAnybodyYouKnowItSaysHowManyPlayersHaveAScoreWhoAreNotOnTheBoard()
    {
        (_playersWithAScore[D25.Id], _playersWithAScore[S21.Id]) = (319, 12);
        Enter(S21, P.Stranger, 990_000);
        Enter(S21, P.Countryman, 980_000);
        Passed(S21, P.Rival, 970_000);

        var week = await WeekAsync();

        Assert.Equal(new[] { 319, 0, 0 }, week.Boards.Select(board => board.PlayersBefore));
        Assert.Equal(new[] { 319, 10, 0 }, In(week, WeekCrowd.Community).Select(board => board.PlayersBefore));
        Assert.Equal(new[] { 319, 0, 0 }, In(week, WeekCrowd.Rivals).Select(board => board.PlayersBefore));
        Assert.Equal(new[] { 319, 0, 0 }, In(week, WeekCrowd.Country).Select(board => board.PlayersBefore));
    }

    [Fact]
    public async Task HowManyHaveAScoreIsAskedOnceAnHourForEverybodyAndTheNamesComeWithTheOnesOnTheBoards()
    {
        Passed(D25, P.Rival, 990_000);
        Enter(S21, P.Stranger, 990_000);

        await WeekAsync();
        await WeekAsync();

        _scores.Verify(scores => scores.GetChartScoreAggregates(MixEnum.Phoenix2, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(2, _users.Invocations.Count);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-009")]
    [Trait("Verifies", "WEEKPAGE-015")]
    [Trait("Verifies", "WEEKPAGE-016")]
    public async Task TheDailyStepAFinishedWeekAndSomebodySignedOutHaveNoneOfIt()
    {
        foreach (var chart in new[] { D25, Daily }) Passed(chart, P.Me, 990_000);
        Passed(D25, P.Rival, 980_000);
        Passed(Daily, P.Rival, 980_000);
        _playersWithAScore[D25.Id] = _playersWithAScore[Daily.Id] = 319;
        Enter(D25, P.Clubmate, 900_000, isFinished: true);

        var running = await WeekAsync(isOnTheWeek: Daily);
        Assert.NotNull(running.Boards.Single(board => board.Chart == Daily).YourBest);
        Assert.All(running.Groups.Select(group => group.Daily!).Append(running.Daily!.Board), HasNone);

        _scores.Invocations.Clear();
        var finished = await WeekAsync(isFinished: true);
        var nobodys = await WeekAsync(isSignedIn: false);
        Assert.All(finished.Groups.SelectMany(group => group.Boards).Concat(finished.Boards).Concat(nobodys.Boards), HasNone);
        Assert.Empty(_scores.Invocations);

        static void HasNone(WeekBoard board) => Assert.Equal((null, 0, 0), (board.YourBest, board.Before.Count, board.PlayersBefore));
    }

    private static IReadOnlyList<WeekBoard> In(WeekView week, WeekCrowd crowd) => week.Groups.Single(group => group.Crowd == crowd).Boards;

    private static Chart On(ChartType type, int level) => new ChartBuilder().WithType(type).WithLevel(level).WithMix(MixEnum.Phoenix2).Build();

    private void Enter(Chart chart, Guid player, int score, bool isBroken = false, bool isFinished = false)
    {
        _entries.Add(new WeeklyTournamentEntry(player, chart.Id, score, isBroken ? null : PhoenixPlate.SuperbGame, isBroken, null, 20, isFinished ? null : WeekBegan.AddDays(2)));
    }

    private void Passed(Chart chart, Guid player, int score, DateTimeOffset? on = null)
    {
        _bests.Add(new UserPhoenixScore(player, chart.Id, "Anonymous", score, PhoenixPlate.FairGame, false, false, on ?? WeekBegan.AddDays(-40)));
    }

    private static User PlayerBy(Guid id) => InPeru.Contains(id) ? new UserBuilder().WithId(id).WithCountry(Peru).WithIsPublic(id != P.Hidden) : new UserBuilder().WithId(id).WithIsPublic(false);

    private Task<WeekView> WeekAsync(bool isSignedIn = true, bool isFinished = false, Chart? isOnTheWeek = null, double singles = 21, double doubles = 25)
    {
        var weeks = new Mock<IWeeklyTournamentRepository>();
        Chart[] drawn = [D25, S21, isOnTheWeek ?? D20];
        weeks.Setup(each => each.GetPastDates(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync([LastWeek]);
        weeks.Setup(each => each.GetPastEntries(MixEnum.Phoenix2, LastWeek, It.IsAny<CancellationToken>())).ReturnsAsync(_entries.ToArray());
        weeks.Setup(each => each.GetWeeklyCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync(drawn.Select(chart => new WeeklyTournamentChart(chart.Id, WeekEnd)).ToArray());
        weeks.Setup(each => each.GetEntriesWithSources(MixEnum.Phoenix2, null, It.IsAny<CancellationToken>())).ReturnsAsync(_entries.Select(entry => (entry, ChallengeEntrySource.Official)).ToArray());
        _users.Setup(users => users.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) => ids.Select(PlayerBy).ToArray());
        _users.Setup(users => users.GetPublicUserIdsFrom(Peru, It.IsAny<CancellationToken>())).ReturnsAsync([P.Me, P.Countryman]);
        _users.Setup(users => users.GetUsersAndPublicOnesFrom(Peru, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Name _, IReadOnlyCollection<Guid> ids, CancellationToken _) => ids.Union([P.Me, P.Countryman]).Select(PlayerBy).ToArray());
        _scores.Setup(scores => scores.GetPlayerScores(MixEnum.Phoenix2, It.IsAny<IEnumerable<Guid>>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IEnumerable<Guid> players, IEnumerable<Guid> charts, CancellationToken _) => _bests.Where(best => players.Contains(best.UserId) && charts.Contains(best.ChartId)).ToArray());
        _scores.Setup(scores => scores.GetChartScoreAggregates(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync(() => _playersWithAScore.Select(chart => new ChartScoreAggregate(chart.Key, chart.Value)).ToArray());
        var steps = new Mock<IDailyStepRepository>();
        steps.Setup(each => each.GetCurrentChart(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync(new DailyStepBoard(Daily.Id, WeekBegan.AddDays(3), false, WeekBegan.AddDays(4)));
        steps.Setup(each => each.GetEntries(MixEnum.Phoenix2, Daily.Id, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var stats = new Mock<IPlayerStatsReader>();
        stats.Setup(each => each.GetStats(MixEnum.Phoenix2, P.Me, It.IsAny<CancellationToken>())).ReturnsAsync(new PlayerStatsRecordBuilder().WithUserId(P.Me).WithCompetitiveLevels(0, singles, doubles).Build());
        var charts = new Mock<IChartRepository>();
        charts.Setup(each => each.GetCharts(MixEnum.Phoenix2, It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, DifficultyLevel? _, ChartType? _, IEnumerable<Guid>? ids, CancellationToken _) => new[] { D25, S21, D20, Daily }.Where(chart => ids!.Contains(chart.Id)).ToArray());
        return new GetWeekHandler(weeks.Object, steps.Object, charts.Object, _users.Object, stats.Object, _circle.BuildReader(), _scores.Object, new FinishedWeeks(_cache), _cache, FakeDateTime.At(WeekBegan.AddDays(3)).Object)
            .Handle(new GetWeekQuery(MixEnum.Phoenix2, isSignedIn ? P.Me : null, isFinished ? DateOnly.FromDateTime(LastWeek.UtcDateTime) : null, isSignedIn ? Peru : null), CancellationToken.None);
    }
}

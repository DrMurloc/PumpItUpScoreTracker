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

public sealed class WeekInGroupsTests
{
    private const string Peru = "Peru";

    private static readonly DateTimeOffset Thursday = new(2026, 11, 26, 20, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset LastWeek = new(2026, 11, 23, 5, 0, 6, TimeSpan.Zero);
    private static readonly (Guid Me, Guid Rival, Guid Clubmate, Guid Other, Guid Countryman, Guid Stranger) P = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    private static readonly Chart S21 = On(ChartType.Single, 21);
    private static readonly Chart D20 = On(ChartType.Double, 20);
    private static readonly Chart S18 = On(ChartType.Single, 18);
    private static readonly Chart Daily = On(ChartType.Single, 17);

    private readonly List<WeeklyTournamentEntry> _entries = [];
    private readonly List<DailyStepEntry> _today = [];
    private readonly HashSet<Guid> _publicInPeru = [];
    private readonly Mock<IWeeklyTournamentRepository> _weeks = new();
    private readonly Mock<IUserReader> _users = new();
    private readonly FinishedWeeks _finished = new(new MemoryCache(new MemoryCacheOptions()));

    private AudienceBuilder _circle = new();

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    public async Task AGroupHasItsPlayersAndYouPlacedAmongThemselvesAndEverybodyKeepsTheirOwnPlace()
    {
        var players = Enumerable.Range(0, 19).Select(_ => Guid.NewGuid()).ToArray();
        for (var at = 0; at < players.Length; at++) Enter(S21, players[at], 990_000 - at * 1_000);
        Enter(D20, P.Me, 950_000);
        Enter(D20, players[10], 960_000);
        _circle.WithCommunity("Example Crew", players[3], players[10]);

        var week = await WeekAsync();

        var crew = week.Groups.Single(group => group.Crowd == WeekCrowd.Community);
        Assert.Equal(new[] { (1, players[3]), (2, players[10]) }, Placed(crew.Boards[0]));
        Assert.Equal(new[] { (1, players[10]), (2, P.Me) }, Placed(crew.Boards[1]));
        Assert.Equal(new[] { 4, 11 }, week.Boards[0].Rows.Where(row => week.Known.ContainsKey(row.UserId)).Select(row => row.Place));
        Assert.Equal(19, week.Boards[0].Rows.Count);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    public async Task ATieInAGroupSharesItsPlaceAndTheNextOneSkipsAndYourNextPlaceIsTheGroups()
    {
        Enter(S21, P.Stranger, 990_000);
        Enter(S21, P.Rival, 980_000);
        Enter(S21, P.Clubmate, 980_000);
        Enter(S21, P.Other, 975_000);
        Enter(S21, P.Me, 970_000);
        _circle.WithRivals(P.Rival, P.Clubmate);

        var week = await WeekAsync();

        var rivals = week.Groups.Single(group => group.Crowd == WeekCrowd.Rivals).Boards[0];
        Assert.Equal(new[] { 1, 1, 3 }, rivals.Rows.Select(row => row.Place));
        Assert.Equal(new WeekStanding(3, new NextPlace(1, 10_001)), rivals.Yours);
        Assert.Equal(new WeekStanding(5, new NextPlace(4, 5_001)), week.Boards[0].Yours);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    public async Task OnLimboDayTheLowestPassIsFirstInAGroupToo()
    {
        foreach (var (player, score) in new[] { (P.Stranger, 610_000), (P.Rival, 620_000), (P.Me, 640_000) }) _today.Add(new DailyStepEntry(player, Daily.Id, score, PhoenixPlate.RoughGame, false, 20, ChallengeEntrySource.Official));
        Enter(S21, P.Stranger, 990_000);
        _circle.WithRivals(P.Rival);

        var rivals = (await WeekAsync()).Groups[0];

        Assert.Equal(new[] { (1, P.Rival), (2, P.Me) }, Placed(rivals.Daily!));
        Assert.Equal(new WeekStanding(2, new NextPlace(1, 20_001)), rivals.Daily!.Yours);
        Assert.Null(rivals.OpensOn);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    public async Task TheGroupsAreRivalsEachCommunityTheCountryAndEverybodyOfThemTogether()
    {
        foreach (var player in new[] { P.Rival, P.Clubmate, P.Other, P.Countryman, P.Stranger, P.Me }) Enter(S21, player, 900_000);
        _circle.WithRivals(P.Rival).WithCommunity("Second Crew", P.Other).WithCommunity("Example Crew", P.Clubmate, P.Rival);
        _publicInPeru.UnionWith([P.Countryman, P.Me]);

        var groups = (await WeekAsync()).Groups;

        Assert.Equal(new[] { (WeekCrowd.Rivals, null), (WeekCrowd.Community, "Example Crew"), (WeekCrowd.Community, "Second Crew"), (WeekCrowd.Country, null), (WeekCrowd.Known, (string?)null) },
            groups.Select(group => (group.Crowd, group.Community?.ToString())));
        Assert.Equal(new[] { new[] { P.Rival, P.Me }, [P.Rival, P.Clubmate, P.Me], [P.Other, P.Me], [P.Countryman, P.Me], [P.Rival, P.Clubmate, P.Other, P.Countryman, P.Me] },
            groups.Select(group => group.Boards[0].Rows.Select(row => row.UserId).ToArray()));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    public async Task AGroupThatWouldHoldNobodyIsNotThere()
    {
        Enter(S21, P.Stranger, 990_000);
        _circle.WithCommunity("Only Me");
        _publicInPeru.Add(P.Me);
        Assert.Empty((await WeekAsync()).Groups);
        Assert.Empty((await WeekAsync()).Known);

        _circle.WithRivals(P.Rival);
        Assert.Equal(new[] { WeekCrowd.Rivals, WeekCrowd.Known }, (await WeekAsync()).Groups.Select(group => group.Crowd));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    public async Task SomebodySignedOutHasNoGroupsAndNobodyIsAskedWhoTheyKnow()
    {
        Enter(S21, P.Rival, 990_000);
        _circle.WithRivals(P.Rival);

        var week = await WeekAsync(isSignedIn: false);

        Assert.Empty(week.Groups);
        Assert.Empty(week.Known);
        _users.Verify(users => users.GetUsersAndPublicOnesFrom(It.IsAny<Name>(), It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    [Trait("Verifies", "WEEKPAGE-013")]
    public async Task APrivatePlayerFromYourCountryIsOnTheBoardAndNothingSaysTheyAreFromThere()
    {
        Enter(S21, P.Stranger, 990_000);
        Enter(S21, P.Countryman, 980_000);
        Enter(D20, P.Stranger, 990_000);
        _publicInPeru.Add(P.Countryman);

        var week = await WeekAsync();

        Assert.Equal(new[] { P.Stranger, P.Countryman }, week.Boards[0].Rows.Select(row => row.UserId));
        Assert.Equal(new[] { P.Countryman }, week.Known.Keys);
        Assert.All(week.Groups, group => Assert.DoesNotContain(group.Boards.SelectMany(board => board.Rows), row => row.UserId == P.Stranger));
        Assert.All(week.Groups, group => Assert.Empty(group.Boards[1].Rows));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-013")]
    public async Task WhoSomebodyIsToYouIsSaidOnceForEverybodyYouKnowAndNotForYou()
    {
        foreach (var player in new[] { P.Me, P.Rival, P.Clubmate, P.Countryman, P.Stranger }) Enter(S21, player, 900_000);
        _circle.WithRivals(P.Rival).WithCommunity("Example Crew", P.Clubmate, P.Rival);
        _publicInPeru.UnionWith([P.Me, P.Rival, P.Countryman]);

        var known = (await WeekAsync()).Known;

        Assert.Equal(3, known.Count);
        Assert.Equal(new WeekAcquaintance(true, true, true), known[P.Rival]);
        Assert.Equal(new WeekAcquaintance(false, true, false), known[P.Clubmate]);
        Assert.Equal(new WeekAcquaintance(false, false, true), known[P.Countryman]);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-009")]
    [Trait("Verifies", "WEEKPAGE-012")]
    public async Task AFinishedWeekIsKeptForEverybodyAndEachReadersGroupsAreReadAnewOnTopOfIt()
    {
        Enter(S21, P.Rival, 990_000, isFinished: true);
        Enter(S21, P.Countryman, 980_000, isFinished: true);
        Enter(S21, P.Me, 970_000, isFinished: true);
        _circle.WithRivals(P.Rival);
        _publicInPeru.Add(P.Countryman);
        var mine = await WeekAsync(isFinished: true);

        _circle = new AudienceBuilder();
        _publicInPeru.Clear();
        var nobodys = await WeekAsync(isSignedIn: false, isFinished: true);
        var later = await WeekAsync(isFinished: true);

        Assert.Equal(new[] { WeekCrowd.Rivals, WeekCrowd.Country, WeekCrowd.Known }, mine.Groups.Select(group => group.Crowd));
        Assert.Equal(new[] { (1, P.Rival), (2, P.Me) }, Placed(mine.Groups[0].Boards[0]));
        Assert.Equal(new WeekStanding(2), mine.Groups[0].Boards[0].Yours);
        Assert.Empty(nobodys.Groups);
        Assert.Empty(later.Groups);
        foreach (var week in new[] { mine, nobodys, later }) Assert.Equal(new[] { (1, P.Rival), (2, P.Countryman), (3, P.Me) }, Placed(week.Boards[0]));
        _weeks.Verify(weeks => weeks.GetPastEntries(MixEnum.Phoenix2, LastWeek, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-004")]
    public async Task WithoutAPickThePageOpensOnTheNewestEntryOfSomebodyYouKnowWhateverYourLevel()
    {
        Enter(D20, P.Rival, 950_000, Thursday.AddHours(-1));
        Enter(S21, P.Rival, 950_000, Thursday.AddHours(-5));
        Enter(S18, P.Stranger, 950_000, Thursday.AddMinutes(-1));
        Enter(S18, P.Me, 960_000, Thursday);
        _circle.WithRivals(P.Rival);

        Assert.Equal(D20.Id, (await WeekAsync(singles: 18.5, doubles: 14)).OpensOn);

        _circle.WithRivals(P.Other);
        Assert.Equal(S18.Id, (await WeekAsync(singles: 18.5, doubles: 14)).OpensOn);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-004")]
    [InlineData(18.6, 14.0, ChartType.Single, 18)]
    [InlineData(14.0, 20.3, ChartType.Double, 20)]
    [InlineData(9.0, 9.0, ChartType.Double, 20)]
    public async Task AnImportBringsItsScoresWithinAMomentAndTheOneThatSuitsYouOpens(double singles, double doubles, ChartType type, int level)
    {
        Enter(S18, P.Rival, 950_000, Thursday);
        Enter(S21, P.Rival, 950_000, Thursday.AddSeconds(0.7));
        Enter(D20, P.Rival, 950_000, Thursday.AddSeconds(1.4));
        _circle.WithRivals(P.Rival);

        var week = await WeekAsync(singles: singles, doubles: doubles);

        var opens = week.Boards.Single(board => board.Chart.Id == week.OpensOn).Chart;
        Assert.Equal((type, level), (opens.Type, (int)opens.Level));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-014")]
    public async Task EachGroupHasTheChartOfItsNewestEntryAndOnlyWithoutOneYourOwn()
    {
        Enter(S21, P.Rival, 950_000, Thursday.AddHours(-9));
        Enter(D20, P.Clubmate, 950_000, Thursday.AddHours(-1));
        Enter(S18, P.Me, 950_000, Thursday);
        _circle.WithRivals(P.Rival).WithCommunity("Example Crew", P.Clubmate).WithCommunity("Second Crew", P.Other);

        var groups = (await WeekAsync()).Groups;

        Assert.Equal(new Guid?[] { S21.Id, D20.Id, S18.Id, D20.Id }, groups.Select(group => group.OpensOn));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-004")]
    [Trait("Verifies", "WEEKPAGE-014")]
    public async Task InAFinishedWeekAGroupOpensOnTheBoardYouPlacedHighestOnOrElseOnTheFullestItIsOn()
    {
        foreach (var (chart, player, score) in new[]
                 {
                     (S21, P.Stranger, 990_000), (S21, P.Me, 985_000), (S21, P.Rival, 980_000), (D20, P.Me, 960_000), (D20, P.Stranger, 950_000), (S18, P.Clubmate, 940_000), (S18, P.Other, 930_000), (S18, P.Stranger, 920_000)
                 }) Enter(chart, player, score, isFinished: true);
        _circle.WithRivals(P.Rival).WithCommunity("Example Crew", P.Clubmate, P.Rival).WithCommunity("Second Crew", P.Countryman);

        Assert.Equal(new Guid?[] { D20.Id, D20.Id, D20.Id, D20.Id }, (await WeekAsync(isFinished: true)).Groups.Select(group => group.OpensOn));

        _entries.RemoveAll(entry => entry.UserId == P.Me);
        _finished.LetGo();
        Assert.Equal(new Guid?[] { S21.Id, S18.Id, null, S18.Id }, (await WeekAsync(isFinished: true)).Groups.Select(group => group.OpensOn));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-014")]
    public async Task AGroupNobodyOfWhichHasPlayedYetIsThereAndOpensNothing()
    {
        Enter(S21, P.Stranger, 950_000);
        _circle.WithRivals(P.Rival);

        var rivals = (await WeekAsync()).Groups[0];

        Assert.Equal((WeekCrowd.Rivals, null), (rivals.Crowd, rivals.OpensOn));
        Assert.All(rivals.Boards, board => Assert.Empty(board.Rows));
    }

    private static Chart On(ChartType type, int level) => new ChartBuilder().WithType(type).WithLevel(level).WithMix(MixEnum.Phoenix2).Build();

    private static IEnumerable<(int, Guid)> Placed(WeekBoard board) => board.Rows.Select(row => (row.Place, row.UserId));

    private void Enter(Chart chart, Guid player, int score, DateTimeOffset? at = null, bool isFinished = false)
    {
        _entries.Add(new WeeklyTournamentEntry(player, chart.Id, score, PhoenixPlate.SuperbGame, false, null, 20, isFinished ? null : at ?? Thursday.AddDays(-2)));
    }

    private Task<WeekView> WeekAsync(bool isSignedIn = true, bool isFinished = false, double singles = 20, double doubles = 20)
    {
        _weeks.Setup(weeks => weeks.GetPastDates(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync([LastWeek]);
        _weeks.Setup(weeks => weeks.GetPastEntries(MixEnum.Phoenix2, LastWeek, It.IsAny<CancellationToken>())).ReturnsAsync(_entries.ToArray());
        _weeks.Setup(weeks => weeks.GetWeeklyCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { S18, D20, S21 }.Select(chart => new WeeklyTournamentChart(chart.Id, LastWeek.AddDays(7))).ToArray());
        _weeks.Setup(weeks => weeks.GetEntriesWithSources(MixEnum.Phoenix2, null, It.IsAny<CancellationToken>())).ReturnsAsync(_entries.Select(entry => (entry, ChallengeEntrySource.Official)).ToArray());
        _users.Setup(users => users.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) => ids.Select(id => new UserBuilder().WithId(id).Build()).ToArray());
        _users.Setup(users => users.GetPublicUserIdsFrom(Peru, It.IsAny<CancellationToken>())).ReturnsAsync(() => _publicInPeru.ToArray());
        _users.Setup(users => users.GetUsersAndPublicOnesFrom(Peru, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Name _, IReadOnlyCollection<Guid> ids, CancellationToken _) => ids.Union(_publicInPeru).Select(id => new UserBuilder().WithId(id).WithCountry(Peru).WithIsPublic(_publicInPeru.Contains(id)).Build()).ToArray());
        var steps = new Mock<IDailyStepRepository>();
        steps.Setup(each => each.GetCurrentChart(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync(_today.Count == 0 ? null : new DailyStepBoard(Daily.Id, Thursday, true, Thursday.AddDays(1)));
        steps.Setup(each => each.GetEntries(MixEnum.Phoenix2, Daily.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_today.ToArray());
        var stats = new Mock<IPlayerStatsReader>();
        stats.Setup(each => each.GetStats(MixEnum.Phoenix2, P.Me, It.IsAny<CancellationToken>())).ReturnsAsync(new PlayerStatsRecordBuilder().WithUserId(P.Me).WithCompetitiveLevels(0, singles, doubles).Build());
        var charts = new Mock<IChartRepository>();
        charts.Setup(each => each.GetCharts(MixEnum.Phoenix2, It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, DifficultyLevel? _, ChartType? _, IEnumerable<Guid>? ids, CancellationToken _) => new[] { S21, D20, S18, Daily }.Where(chart => ids!.Contains(chart.Id)).ToArray());
        return new GetWeekHandler(_weeks.Object, steps.Object, charts.Object, _users.Object, stats.Object, _circle.BuildReader(), Mock.Of<IScoreReader>(), _finished, new MemoryCache(new MemoryCacheOptions()), FakeDateTime.At(Thursday).Object)
            .Handle(new GetWeekQuery(MixEnum.Phoenix2, isSignedIn ? P.Me : null, isFinished ? DateOnly.FromDateTime(LastWeek.UtcDateTime) : null, isSignedIn ? Peru : null), CancellationToken.None);
    }
}

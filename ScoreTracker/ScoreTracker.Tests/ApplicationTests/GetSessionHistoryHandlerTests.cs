using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetSessionHistoryHandlerTests
{
    private const string Tool = "api:capture-tool";

    private static readonly Guid Player = Guid.NewGuid();
    private static readonly DateTimeOffset Evening = new(2026, 12, 4, 20, 0, 0, TimeSpan.Zero);
    private static readonly JudgementCounts Judged = new(900, 40, 5, 2, 3);
    private static readonly Chart D22 = new ChartBuilder().WithType(ChartType.Double).WithLevel(22)
        .WithMix(MixEnum.Phoenix2).WithNoteCount(1000).Lasting(120).Build();
    private static readonly Chart S18 = new ChartBuilder().WithLevel(18)
        .WithMix(MixEnum.Phoenix2).WithNoteCount(800).Lasting(100).Build();

    private readonly Mock<IScoreJournalRepository> _journal = new();
    private readonly Mock<IScoreSessionRepository> _sessions = new();
    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ICurrentUserAccessor> _viewer = new();
    private readonly List<ScoreJournalEntry> _plays = new();
    private readonly List<ScoreSessionRecord> _stored = new();
    private readonly HashSet<Guid> _passedOnOtherMixes = new();

    public GetSessionHistoryHandlerTests()
    {
        GivenThePlayerIsPublic(true);
        _journal.Setup(j => j.GetEveryPlay(Player, MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_plays);
        _journal.Setup(j => j.GetChartsPassedOnOtherMixes(Player, MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_passedOnOtherMixes);
        _sessions.Setup(s => s.ListFor(Player, It.IsAny<CancellationToken>())).ReturnsAsync(_stored);
        _charts.Setup(c => c.GetCharts(MixEnum.Phoenix2, It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
            It.IsAny<IEnumerable<Guid>?>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { D22, S18 });
    }

    private void GivenThePlayerIsPublic(bool isPublic)
    {
        _users.Setup(u => u.GetUser(Player, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserBuilder().WithId(Player).WithIsPublic(isPublic).Build());
    }

    private void GivenTheViewerIs(Guid viewer)
    {
        _viewer.Setup(c => c.IsLoggedIn).Returns(true);
        _viewer.Setup(c => c.User).Returns(new UserBuilder().WithId(viewer).Build());
    }

    private Guid GivenAnImport(DateTimeOffset startedAt, params PlayBuilder[] plays)
    {
        return GivenAnImport(startedAt, null, plays);
    }

    private Guid GivenAnImport(DateTimeOffset startedAt, string? gameTag, params PlayBuilder[] plays)
    {
        var id = Guid.NewGuid();
        _stored.Add(new ScoreSessionRecord(id, Player, MixEnum.Phoenix2, ScoreJournalEntry.OfficialImportSource,
            gameTag, null, startedAt, startedAt.AddMinutes(1), plays.Length, 0, 0));
        GivenPlays(plays.Select(play => play.In(id)).ToArray());
        return id;
    }

    private void GivenPlays(params PlayBuilder[] plays)
    {
        _plays.AddRange(plays.Select(play => play.By(Player).Build()));
    }

    private static PlayBuilder Play(Chart chart, DateTimeOffset at)
    {
        return new PlayBuilder().On(chart).At(at);
    }

    private static PlayBuilder Pass(Chart chart, DateTimeOffset at, int score = 950_000)
    {
        return Play(chart, at).Scoring(score).AsTheRecord();
    }

    private Task<SessionHistory> History()
    {
        return new GetSessionHistoryHandler(_journal.Object, _sessions.Object, _charts.Object,
                new UserAccessService(_viewer.Object, _users.Object))
            .Handle(new GetSessionHistoryQuery(Player, MixEnum.Phoenix2), CancellationToken.None);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "SESSION-001")]
    public async Task NobodyElseReadsAPrivatePlayersHistory(bool isSignedIn)
    {
        GivenThePlayerIsPublic(false);
        if (isSignedIn) GivenTheViewerIs(Guid.NewGuid());
        GivenAnImport(Evening, Pass(D22, Evening.AddHours(-1)));

        var history = await History();

        Assert.Empty(history.Sessions);
        Assert.Null(history.BeforeSessions);
        _journal.VerifyNoOtherCalls();
        _sessions.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "SESSION-001")]
    public async Task APrivatePlayerReadsTheirOwn()
    {
        GivenThePlayerIsPublic(false);
        GivenTheViewerIs(Player);
        GivenAnImport(Evening, Pass(D22, Evening.AddHours(-1)));

        Assert.Single((await History()).Sessions);
    }

    [Fact]
    [Trait("Verifies", "UNDO-004")]
    public async Task ImportsWithinEightHoursAreOneSessionAndTheOldestComesFirst()
    {
        var alone = GivenAnImport(Evening.AddDays(3), Pass(S18, Evening.AddDays(3).AddHours(-1), 970_000));
        var first = GivenAnImport(Evening, Pass(D22, Evening.AddDays(-21)), Pass(S18, Evening.AddHours(-2)));
        var second = GivenAnImport(Evening.AddHours(8), Pass(D22, Evening.AddHours(7), 960_000));

        var sessions = (await History()).Sessions.Select(session => session.Group).ToArray();

        Assert.Equal(new[] { second, alone }, sessions.Select(session => session.SessionId!.Value));
        Assert.Equal(new[] { first, second }, sessions[0].SessionIds);
        Assert.Equal((Evening.AddDays(-21), Evening.AddHours(7)), (sessions[0].Start, sessions[0].End));
        Assert.Equal(new[] { Evening.AddHours(7), Evening.AddHours(-2), Evening.AddDays(-21) },
            sessions[0].Rows.Select(play => play.OccurredAt));
        Assert.Equal(
            new[] { ScoreEventClassification.Upscore, ScoreEventClassification.NewPass, ScoreEventClassification.NewPass },
            sessions[0].Rows.Select(play => play.Classification));
        Assert.All(sessions, session => Assert.Equal(MixEnum.Phoenix2, session.Mix));
    }

    [Fact]
    public async Task ASessionNamesTheSourceMostOfItsPlaysCameFromAndTheGameTagThatImportRead()
    {
        GivenAnImport(Evening, "MAIN", Pass(D22, Evening.AddHours(-2)));
        GivenAnImport(Evening.AddHours(1), "SECOND", Pass(D22, Evening.AddMinutes(-9), 960_000),
            Pass(S18, Evening.AddMinutes(-5)));
        GivenAnImport(Evening.AddHours(2), Pass(S18, Evening.AddHours(2), 960_000).From(ScoreJournalEntry.ManualSource));
        GivenAnImport(Evening.AddDays(2), Pass(S18, Evening.AddDays(2), 970_000).From(Tool));

        var sessions = (await History()).Sessions;

        Assert.Equal(new[] { (ScoreJournalEntry.OfficialImportSource, "SECOND"), (Tool, null) },
            sessions.Select(session => (session.Group.Source, session.GameTag)));
    }

    [Fact]
    public async Task PlaysFromBeforeSessionsWereKeptAreOneGroupAndNoSession()
    {
        GivenPlays(Pass(D22, Evening.AddDays(-90)).From(ScoreJournalEntry.BackfillSource),
            Pass(S18, Evening.AddDays(-60)).From(ScoreJournalEntry.BackfillSource),
            Pass(S18, Evening.AddDays(-59), 960_000).From(ScoreJournalEntry.ManualSource));
        GivenAnImport(Evening, Pass(D22, Evening.AddHours(-1), 960_000));

        var history = await History();

        var before = history.BeforeSessions!.Group;
        Assert.Null(before.SessionId);
        Assert.Empty(before.SessionIds);
        Assert.Equal((3, ScoreJournalEntry.BackfillSource), (before.Rows.Count, before.Source));
        Assert.Equal((Evening.AddDays(-90), Evening.AddDays(-59)), (before.Start, before.End));
        Assert.Equal(ScoreEventClassification.Upscore,
            Assert.Single(Assert.Single(history.Sessions).Group.Rows).Classification);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-011")]
    public async Task ANewPassSaysTheChartWasPassedOnAnotherMix()
    {
        _passedOnOtherMixes.Add(D22.Id);
        GivenAnImport(Evening, Pass(D22, Evening.AddHours(-1)), Pass(S18, Evening.AddHours(-2)));

        var plays = Assert.Single((await History()).Sessions).Group.Rows;

        Assert.Equal(new[] { (D22.Id, true), (S18.Id, false) }, plays.Select(play => (play.ChartId, play.IsReclear)));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-001")]
    [Trait("Verifies", "NUMBERS-002")]
    [Trait("Verifies", "NUMBERS-003")]
    public async Task ASessionsSumsCountWhatTheLeaderboardsCount()
    {
        var saved = Evening.AddSeconds(30);
        GivenAnImport(Evening, Pass(D22, Evening.AddHours(-3)).Judged(Judged),
            Play(D22, Evening.AddHours(-2)).StageBroken().Judged(new JudgementCounts(400, 50, 25, 25, 0)),
            Play(S18, Evening.AddHours(-1)).StageBroken(), Pass(S18, saved));

        var sums = Assert.Single((await History()).Sessions).Sums;

        Assert.Equal(new SessionHistory.SessionSums(947 + 500, 900 + 400, TimeSpan.FromSeconds(120 + 60), 3, 1, 0),
            sums);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-001")]
    [Trait("Verifies", "NUMBERS-002")]
    [Trait("Verifies", "NUMBERS-003")]
    public async Task AllSessionsTogetherAreThePlayersOwnNumbersOnTheLeaderboards()
    {
        var july = new DateTimeOffset(2026, 7, 10, 20, 0, 0, TimeSpan.Zero);
        GivenPlays(Pass(D22, july).Judged(Judged), Pass(S18, july.AddDays(9)).Judged(Judged),
            Pass(S18, july.AddDays(25), 960_000).Judged(Judged));
        GivenAnImport(Evening.AddHours(-12), Pass(D22, Evening.AddHours(-14), 960_000).Judged(Judged),
            Play(S18, Evening.AddHours(-13)).Scoring(700_000).Broken().Judged(Judged));
        GivenAnImport(Evening, Pass(D22, Evening.AddHours(-1), 1_000_000).Judged(new JudgementCounts(1000, 0, 0, 0, 0)),
            Play(S18, Evening.AddMinutes(-30)).StageBroken().Judged(new JudgementCounts(150, 20, 10, 10, 10)));
        GivenAnImport(Evening.AddDays(1), Pass(S18, Evening.AddDays(1), 990_000).From(ScoreJournalEntry.ManualSource),
            Play(S18, Evening.AddHours(22)).From(Tool).Judged(Judged));

        var history = await History();

        var sums = history.Sessions.Append(history.BeforeSessions!).Select(session => session.Sums).ToArray();
        var numbers = TheLeaderboardsNumbers(Record(D22, 1_000_000), Record(S18, 990_000));
        Assert.Equal(3, history.Sessions.Count);
        Assert.Equal(numbers[PlayerNumberKind.ArrowsPressed], sums.Sum(each => each.Arrows));
        Assert.Equal(numbers[PlayerNumberKind.Perfects], sums.Sum(each => each.Perfects));
        Assert.Equal(numbers[PlayerNumberKind.TimePlayed], sums.Sum(each => each.TimePlayed.TotalSeconds), 6);
        Assert.Equal(numbers[PlayerNumberKind.Plays], sums.Sum(each => each.Plays));
        Assert.Equal(numbers[PlayerNumberKind.DaysPlayed], sums.Sum(each => each.NewDays));
        Assert.Equal(numbers[PlayerNumberKind.PerfectGames], sums.Sum(each => each.PerfectGames));
        Assert.Equal(july.AddDays(25), history.PlaysCountSince);
    }

    private static RecordedPhoenixScore Record(Chart chart, int score)
    {
        return new RecordedPhoenixScore(chart.Id, score, PhoenixPlate.PerfectGame, false, Evening);
    }

    private IReadOnlyDictionary<PlayerNumberKind, double> TheLeaderboardsNumbers(params RecordedPhoenixScore[] records)
    {
        var charts = new[] { D22, S18 };
        var stored = PlayPolicy.Classify(records, _plays
                .Where(play => play.OccurredAt >= PlayPolicy.JudgmentsKeptSince)
                .Select(play => new KeptRow(play,
                    _stored.SingleOrDefault(session => session.Id == play.SessionId)?.StartedAt)),
            charts.ToDictionary(chart => chart.Id));
        return PlayerNumbers.WorkOut(stored, new ChallengeEntries(Array.Empty<WeekEntry>(), Array.Empty<DayEntry>()),
                Array.Empty<RecordedPhoenixScore>(),
                new MixFacts(MixEnum.Phoenix2, charts, Array.Empty<HoldTickChartStat>(), Array.Empty<LimboDay>()))
            .ToDictionary(number => number.Kind, number => number.Value);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-002")]
    public async Task APerfectGameSavedThreeTimesIsOne()
    {
        GivenPlays(
            Pass(D22, Evening, 1_000_000).From(ScoreJournalEntry.BackfillSource).WithPlate(PhoenixPlate.MarvelousGame),
            Pass(D22, Evening.AddDays(1), 1_000_000).From(ScoreJournalEntry.ManualSource)
                .WithPlate(PhoenixPlate.MarvelousGame),
            Pass(D22, Evening.AddDays(1).AddSeconds(1), 1_000_000).From(ScoreJournalEntry.ManualSource)
                .WithPlate(PhoenixPlate.PerfectGame));

        Assert.Equal(1, (await History()).BeforeSessions!.Sums.PerfectGames);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-011")]
    [Trait("Verifies", "HISTORY-012")]
    public async Task EveryPlayReadsAsTheRecentSessionsHaveIt()
    {
        var waysToPlay = new Func<PlayBuilder, PlayBuilder>[]
        {
            play => play.Scoring(900_000).AsTheRecord(), play => play.Scoring(930_000).AsTheRecord(),
            play => play.Scoring(930_000).WithPlate(PhoenixPlate.SuperbGame).AsTheRecord(),
            play => play.WithNoScore().AsTheRecord(), play => play.Scoring(960_000).Broken().AsTheRecord(),
            play => play.Scoring(910_000), play => play.StageBroken().Judged(Judged)
        };
        var night = Guid.NewGuid();
        var everyThreePlays = from first in waysToPlay
            from second in waysToPlay
            from third in waysToPlay
            from isAtOnce in new[] { false, true }
            let chart = Guid.NewGuid()
            from play in new[]
            {
                first(new PlayBuilder().At(Evening)), second(new PlayBuilder().At(Evening.AddMinutes(4))),
                third(new PlayBuilder().At(Evening.AddMinutes(isAtOnce ? 4 : 8)))
            }
            select play.On(chart).In(night);
        GivenPlays(everyThreePlays.ToArray());
        var elsewhere = _plays.Select(play => play.ChartId).Distinct().Where((_, i) => i % 2 == 0)
            .Select(chart => new PlayBuilder().By(Player).On(chart).Playing(MixEnum.Phoenix).AsTheRecord().Build())
            .ToArray();
        _passedOnOtherMixes.UnionWith(elsewhere.Select(play => play.ChartId));
        _journal.Setup(j => j.GetSessionGroups(Player, 1, 1, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((1, new[] { new JournalSessionRows(night, new[] { night }, null, MixEnum.Phoenix2, _plays) }));
        _journal.Setup(j => j.GetChartHistories(Player, It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_plays.Concat(elsewhere).ToArray());

        var told = Assert.Single((await History()).Sessions).Group;
        var today = Assert.Single((await RecentSessions()).Groups);

        Assert.Equal(7 * 7 * 7 * 2 * 3, told.Rows.Count);
        Assert.Equal(InOrder(today.Rows), InOrder(told.Rows));
        Assert.Equal(today with { Rows = told.Rows, SessionIds = told.SessionIds }, told);
        Assert.Equal(today.SessionIds, told.SessionIds);
    }

    private async Task<RecentSessionsPage> RecentSessions()
    {
        var users = new Mock<IUserReader>();
        users.Setup(u => u.GetUser(Player, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserBuilder().WithId(Player).Build());
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetBestXXAttempts(Player, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<BestXXChartAttempt>());
        return await new SessionFeedHandler(_journal.Object, users.Object, _viewer.Object, scores.Object)
            .Handle(new GetRecentSessionsQuery(Player, 1, 1), CancellationToken.None);
    }

    private static IEnumerable<string> InOrder(IEnumerable<RecentSessionsPage.ScoreEventRecord> plays)
    {
        return plays.Select(play => play.ToString()).Order(StringComparer.Ordinal);
    }
}

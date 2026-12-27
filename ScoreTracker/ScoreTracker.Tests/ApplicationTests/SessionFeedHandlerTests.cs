using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class SessionFeedHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid ChartId = Guid.NewGuid();

    [Fact]
    public async Task NonPublicPlayersReadAsAnEmptyPageToAnonymousViewers()
    {
        var ctx = new HandlerContext(isPublic: false);

        var page = await ctx.Handler.Handle(new GetRecentSessionsQuery(UserId),
            CancellationToken.None);

        Assert.Equal(0, page.TotalGroups);
        Assert.Empty(page.Groups);
        ctx.Journal.Verify(j => j.GetSessionGroups(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(),
            It.IsAny<DateTimeOffset?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SCOREAPI-009")]
    [Trait("Verifies", "SESSION-001")]
    public async Task NonPublicPlayersReadAsAnEmptyPageToOtherPlayers()
    {
        var ctx = new HandlerContext(isPublic: false, viewerId: Guid.NewGuid());

        var page = await ctx.Handler.Handle(new GetRecentSessionsQuery(UserId),
            CancellationToken.None);

        Assert.Equal(0, page.TotalGroups);
        Assert.Empty(page.Groups);
        ctx.Journal.Verify(j => j.GetSessionGroups(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(),
            It.IsAny<DateTimeOffset?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SCOREAPI-009")]
    [Trait("Verifies", "SESSION-001")]
    public async Task NonPublicPlayersStillReadTheirOwnSessions()
    {
        var ctx = new HandlerContext(isPublic: false, viewerId: UserId);
        var rows = new[] { Entry(Now, 950000) };
        ctx.GivenGroups(new JournalSessionRows(null, Array.Empty<Guid>(), DateOnly.FromDateTime(Now.Date),
            MixEnum.Phoenix, rows));
        ctx.GivenHistories(rows);

        var page = await ctx.Handler.Handle(new GetRecentSessionsQuery(UserId),
            CancellationToken.None);

        Assert.Equal(1, page.TotalGroups);
        Assert.Single(page.Groups.Single().Rows);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-011")]
    public async Task RowsClassifyAgainstTheChartsPriorJournalState()
    {
        var ctx = new HandlerContext();
        var rows = new[]
        {
            Entry(Now.AddDays(-3), 800000, isBroken: true, source: "backfill"),
            Entry(Now.AddDays(-2), 900000),
            Entry(Now.AddDays(-1), 950000),
            Entry(Now, 950000)
        };
        ctx.GivenGroups(new JournalSessionRows(null, Array.Empty<Guid>(), DateOnly.FromDateTime(Now.Date),
            MixEnum.Phoenix, rows));
        ctx.GivenHistories(rows);

        var page = await ctx.Handler.Handle(new GetRecentSessionsQuery(UserId),
            CancellationToken.None);

        var byTime = page.Groups.Single().Rows.OrderBy(r => r.OccurredAt).ToArray();
        Assert.Equal(ScoreEventClassification.Break, byTime[0].Classification);
        Assert.Equal(ScoreEventClassification.NewPass, byTime[1].Classification);
        Assert.Equal(ScoreEventClassification.Upscore, byTime[2].Classification);
        Assert.Equal(900000, byTime[2].PreviousBest);
        Assert.Equal(ScoreEventClassification.Played, byTime[3].Classification);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-011")]
    public async Task AFailedAttemptThatScoredHigherIsNotTheBarALaterUpscoreClears()
    {
        var ctx = new HandlerContext();
        var rows = new[]
        {
            Entry(Now.AddDays(-2), 960000, isBroken: true, mix: MixEnum.Phoenix2),
            Entry(Now.AddDays(-1), 900000, mix: MixEnum.Phoenix2),
            Entry(Now, 930000, mix: MixEnum.Phoenix2)
        };
        ctx.GivenGroups(new JournalSessionRows(null, Array.Empty<Guid>(), DateOnly.FromDateTime(Now.Date),
            MixEnum.Phoenix2, rows));
        ctx.GivenHistories(rows);

        var page = await ctx.Handler.Handle(new GetRecentSessionsQuery(UserId), CancellationToken.None);

        var latest = page.Groups.Single().Rows.Single(r => r.OccurredAt == Now);
        Assert.Equal(ScoreEventClassification.Upscore, latest.Classification);
        Assert.Equal(900000, latest.PreviousBest);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-011")]
    public async Task APlayThatNeverBecameTheRecordStillCarriesTheBestPassBeforeIt()
    {
        var ctx = new HandlerContext();
        var record = Entry(Now.AddDays(-1), 960000, mix: MixEnum.Phoenix2);
        var observed = new ScoreJournalEntry(Now, "officialImport", UserId, ChartId, 955000, PhoenixPlate.FairGame,
            false, MixEnum.Phoenix2, IsBest: false);
        var rows = new[] { record, observed };
        ctx.GivenGroups(new JournalSessionRows(null, Array.Empty<Guid>(), DateOnly.FromDateTime(Now.Date),
            MixEnum.Phoenix2, rows));
        ctx.GivenHistories(rows);

        var page = await ctx.Handler.Handle(new GetRecentSessionsQuery(UserId), CancellationToken.None);

        var row = page.Groups.Single().Rows.Single(r => r.OccurredAt == Now);
        Assert.Equal(ScoreEventClassification.Played, row.Classification);
        Assert.Equal(960000, row.PreviousBest);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-011")]
    public async Task AStageBreakReadsAsPlayedAndCarriesTheFlagAndHowManyNotesItJudged()
    {
        var ctx = new HandlerContext();
        var judgements = new JudgementCounts(244, 5, 2, 1, 110);
        var stageBreak = new ScoreJournalEntry(Now, "officialImport", UserId, ChartId, null, null, true,
            MixEnum.Phoenix2, null, judgements, false, IsStageBroken: true);
        var rows = new[] { Entry(Now.AddDays(-1), 900000, mix: MixEnum.Phoenix2), stageBreak };
        ctx.GivenGroups(new JournalSessionRows(null, Array.Empty<Guid>(), DateOnly.FromDateTime(Now.Date),
            MixEnum.Phoenix2, rows));
        ctx.GivenHistories(rows);

        var page = await ctx.Handler.Handle(new GetRecentSessionsQuery(UserId), CancellationToken.None);

        var row = page.Groups.Single().Rows.Single(r => r.OccurredAt == Now);
        Assert.True(row.IsStageBroken);
        Assert.True(row.IsBroken);
        Assert.Null(row.Score);
        Assert.Equal(362, row.JudgedNotes);
        Assert.Equal(judgements, row.Judgements);
        Assert.Equal(ScoreEventClassification.Played, row.Classification);
        var pass = page.Groups.Single().Rows.Single(r => r.OccurredAt != Now);
        Assert.False(pass.IsStageBroken);
        Assert.Null(pass.JudgedNotes);
        Assert.Null(pass.Judgements);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-011")]
    public async Task FirstPlayInANewMixIsANewPassDespitePriorHistoryInAnotherMix()
    {
        var ctx = new HandlerContext();
        var priorMixBest = Entry(Now.AddMonths(-2), 961000, mix: MixEnum.Phoenix);
        var firstPhoenix2 = Entry(Now, 949000, mix: MixEnum.Phoenix2);
        ctx.GivenGroups(new JournalSessionRows(null, Array.Empty<Guid>(), DateOnly.FromDateTime(Now.Date),
            MixEnum.Phoenix2, new[] { firstPhoenix2 }));
        ctx.GivenHistories(new[] { priorMixBest, firstPhoenix2 });

        var page = await ctx.Handler.Handle(new GetRecentSessionsQuery(UserId),
            CancellationToken.None);

        var row = page.Groups.Single().Rows.Single();
        Assert.Equal(ScoreEventClassification.NewPass, row.Classification);
        Assert.Null(row.PreviousBest);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-011")]
    public async Task FirstPlayInANewMixThatBeatsAnotherMixsBestIsStillANewPass()
    {
        var ctx = new HandlerContext();
        var priorMixBest = Entry(Now.AddMonths(-2), 981199, mix: MixEnum.Phoenix);
        var firstPhoenix2 = Entry(Now, 981239, mix: MixEnum.Phoenix2);
        ctx.GivenGroups(new JournalSessionRows(null, Array.Empty<Guid>(), DateOnly.FromDateTime(Now.Date),
            MixEnum.Phoenix2, new[] { firstPhoenix2 }));
        ctx.GivenHistories(new[] { priorMixBest, firstPhoenix2 });

        var page = await ctx.Handler.Handle(new GetRecentSessionsQuery(UserId),
            CancellationToken.None);

        var row = page.Groups.Single().Rows.Single();
        Assert.Equal(ScoreEventClassification.NewPass, row.Classification);
        Assert.Null(row.PreviousBest);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-011")]
    public async Task AFirstPassOnAChartClearedInAnotherMixIsFlaggedAsAReclear()
    {
        var ctx = new HandlerContext();
        var p1 = Entry(Now.AddMonths(-2), 961000, mix: MixEnum.Phoenix);
        var p2 = Entry(Now, 949000, mix: MixEnum.Phoenix2);
        ctx.GivenGroups(new JournalSessionRows(null, Array.Empty<Guid>(), DateOnly.FromDateTime(Now.Date),
            MixEnum.Phoenix2, new[] { p2 }));
        ctx.GivenHistories(new[] { p1, p2 });

        var page = await ctx.Handler.Handle(new GetRecentSessionsQuery(UserId), CancellationToken.None);

        var row = page.Groups.Single().Rows.Single();
        Assert.Equal(ScoreEventClassification.NewPass, row.Classification);
        Assert.True(row.IsReclear);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-011")]
    public async Task AFirstEverPassWithNoHistoryElsewhereIsNotAReclear()
    {
        var ctx = new HandlerContext();
        var p2 = Entry(Now, 982000, mix: MixEnum.Phoenix2);
        ctx.GivenGroups(new JournalSessionRows(null, Array.Empty<Guid>(), DateOnly.FromDateTime(Now.Date),
            MixEnum.Phoenix2, new[] { p2 }));
        ctx.GivenHistories(new[] { p2 });

        var page = await ctx.Handler.Handle(new GetRecentSessionsQuery(UserId), CancellationToken.None);

        var row = page.Groups.Single().Rows.Single();
        Assert.Equal(ScoreEventClassification.NewPass, row.Classification);
        Assert.False(row.IsReclear);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-012")]
    public async Task EveryRowCarriesItsNumberAmongEveryPlayOfTheChartInItsMix()
    {
        var ctx = new HandlerContext();
        var phoenix1 = Entry(Now.AddMonths(-3), 990000, mix: MixEnum.Phoenix);
        var earlier = new[]
        {
            Entry(Now.AddDays(-9), 880000, mix: MixEnum.Phoenix2),
            new ScoreJournalEntry(Now.AddDays(-9).AddMinutes(4), "officialImport", UserId, ChartId, 870000,
                PhoenixPlate.FairGame, false, MixEnum.Phoenix2, IsBest: false),
            Entry(Now.AddDays(-2), 910000, mix: MixEnum.Phoenix2)
        };
        var tonight = new[]
        {
            new ScoreJournalEntry(Now.AddMinutes(-10), "officialImport", UserId, ChartId, 905000,
                PhoenixPlate.FairGame, false, MixEnum.Phoenix2, IsBest: false),
            Entry(Now, 930000, mix: MixEnum.Phoenix2)
        };
        ctx.GivenGroups(new JournalSessionRows(null, Array.Empty<Guid>(), DateOnly.FromDateTime(Now.Date),
            MixEnum.Phoenix2, tonight));
        ctx.GivenHistories(earlier.Concat(tonight).Append(phoenix1));

        var page = await ctx.Handler.Handle(new GetRecentSessionsQuery(UserId), CancellationToken.None);

        var rows = page.Groups.Single().Rows.OrderBy(r => r.OccurredAt).ToArray();
        Assert.Equal(4, rows[0].PlayNumber);
        Assert.Equal(5, rows[1].PlayNumber);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-012")]
    public async Task AStageBreakIsAPlayTheNumberCounts()
    {
        var ctx = new HandlerContext();
        var stageBreak = new ScoreJournalEntry(Now.AddMinutes(-5), "officialImport", UserId, ChartId, null, null,
            true, MixEnum.Phoenix2, IsBest: false, IsStageBroken: true);
        var pass = Entry(Now, 912000, mix: MixEnum.Phoenix2);
        var rows = new[] { stageBreak, pass };
        ctx.GivenGroups(new JournalSessionRows(null, Array.Empty<Guid>(), DateOnly.FromDateTime(Now.Date),
            MixEnum.Phoenix2, rows));
        ctx.GivenHistories(rows);

        var page = await ctx.Handler.Handle(new GetRecentSessionsQuery(UserId), CancellationToken.None);

        Assert.Equal(2, page.Groups.Single().Rows.Single(r => r.OccurredAt == Now).PlayNumber);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-011")]
    public async Task PlateOnlyImprovementsClassifyAsUpscores()
    {
        var ctx = new HandlerContext();
        var rows = new[]
        {
            Entry(Now.AddDays(-1), 950000, plate: PhoenixPlate.FairGame),
            Entry(Now, 950000, plate: PhoenixPlate.SuperbGame)
        };
        ctx.GivenGroups(new JournalSessionRows(null, Array.Empty<Guid>(), DateOnly.FromDateTime(Now.Date),
            MixEnum.Phoenix, rows));
        ctx.GivenHistories(rows);

        var page = await ctx.Handler.Handle(new GetRecentSessionsQuery(UserId),
            CancellationToken.None);

        var latest = page.Groups.Single().Rows.OrderBy(r => r.OccurredAt).Last();
        Assert.Equal(ScoreEventClassification.Upscore, latest.Classification);
    }

    [Fact]
    [Trait("Verifies", "SESSION-033")]
    public async Task GroupsCarryDominantSourceAndTimeSpan()
    {
        var sessionId = Guid.NewGuid();
        var ctx = new HandlerContext();
        var rows = new[]
        {
            Entry(Now.AddMinutes(-90), 900000, sessionId: sessionId, source: "officialImport"),
            Entry(Now, 950000, sessionId: sessionId, source: "officialImport")
        };
        ctx.GivenGroups(new JournalSessionRows(sessionId, new[] { sessionId }, null, MixEnum.Phoenix, rows));
        ctx.GivenHistories(rows);

        var page = await ctx.Handler.Handle(new GetRecentSessionsQuery(UserId),
            CancellationToken.None);

        var group = page.Groups.Single();
        Assert.Equal(sessionId, group.SessionId);
        Assert.Equal("officialImport", group.Source);
        Assert.Equal(Now.AddMinutes(-90), group.Start);
        Assert.Equal(Now, group.End);
        Assert.Equal(Now, group.Rows[0].OccurredAt);
    }

    [Fact]
    public async Task GroupsCarryEveryStoredSessionFoldedIntoThem()
    {
        var first = Guid.NewGuid();
        var last = Guid.NewGuid();
        var ctx = new HandlerContext();
        var rows = new[]
        {
            Entry(Now.AddMinutes(-40), 900000, sessionId: first, source: "officialImport"),
            Entry(Now, 950000, sessionId: last, source: "officialImport")
        };
        ctx.GivenGroups(new JournalSessionRows(last, new[] { first, last }, null, MixEnum.Phoenix, rows));
        ctx.GivenHistories(rows);

        var page = await ctx.Handler.Handle(new GetRecentSessionsQuery(UserId), CancellationToken.None);

        var group = page.Groups.Single();
        Assert.Equal(last, group.SessionId);
        Assert.Equal(new[] { first, last }, group.SessionIds);
        Assert.Equal(2, group.Rows.Count);
    }

    [Fact]
    public async Task ASessionAnUndoEmptiedBetweenTheTwoReadsIsDropped()
    {
        var ctx = new HandlerContext();
        var rows = new[] { Entry(Now, 950000) };
        ctx.GivenGroups(
            new JournalSessionRows(Guid.NewGuid(), new[] { Guid.NewGuid() }, null, MixEnum.Phoenix,
                Array.Empty<ScoreJournalEntry>()),
            new JournalSessionRows(null, Array.Empty<Guid>(), DateOnly.FromDateTime(Now.Date), MixEnum.Phoenix,
                rows));
        ctx.GivenHistories(rows);

        var page = await ctx.Handler.Handle(new GetRecentSessionsQuery(UserId), CancellationToken.None);

        Assert.Single(page.Groups);
    }

    [Fact]
    [Trait("Verifies", "SESSION-004")]
    public async Task ALinkToAnyImportOfANightOpensTheWholeNightClassified()
    {
        var first = Guid.NewGuid();
        var last = Guid.NewGuid();
        var ctx = new HandlerContext();
        var rows = new[]
        {
            Entry(Now.AddMinutes(-40), 900000, sessionId: first, source: "officialImport"),
            Entry(Now, 950000, sessionId: last, source: "officialImport")
        };
        ctx.Journal.Setup(j => j.GetSessionGroupContaining(UserId, first, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new JournalSessionRows(last, new[] { first, last }, null, MixEnum.Phoenix, rows));
        ctx.GivenHistories(rows);

        var group = await ctx.Handler.Handle(new GetSessionContainingQuery(UserId, first), CancellationToken.None);

        Assert.NotNull(group);
        Assert.Equal(last, group!.SessionId);
        var byTime = group.Rows.OrderBy(r => r.OccurredAt).ToArray();
        Assert.Equal(ScoreEventClassification.NewPass, byTime[0].Classification);
        Assert.Equal(ScoreEventClassification.Upscore, byTime[1].Classification);
    }

    [Fact]
    [Trait("Verifies", "SESSION-005")]
    public async Task ALinkToAnImportWithNoPlaysLeftFindsNothing()
    {
        var ctx = new HandlerContext();

        var group = await ctx.Handler.Handle(new GetSessionContainingQuery(UserId, Guid.NewGuid()),
            CancellationToken.None);

        Assert.Null(group);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-007")]
    public async Task TheLatestSessionOnAMixIsClassifiedAsTheFeedDoes()
    {
        var session = Guid.NewGuid();
        var ctx = new HandlerContext();
        var rows = new[]
        {
            Entry(Now.AddMinutes(-40), 900000, sessionId: session, mix: MixEnum.Phoenix2),
            Entry(Now, 950000, sessionId: session, mix: MixEnum.Phoenix2)
        };
        ctx.Journal.Setup(j => j.GetLatestSessionGroup(UserId, MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new JournalSessionRows(session, new[] { session }, null, MixEnum.Phoenix2, rows));
        ctx.GivenHistories(rows);

        var latest = await ctx.Handler.Handle(new GetLatestSessionQuery(UserId, MixEnum.Phoenix2), CancellationToken.None);

        Assert.Equal(new[] { ScoreEventClassification.Upscore, ScoreEventClassification.NewPass }, latest!.Rows.Select(r => r.Classification));
        Assert.Null(await ctx.Handler.Handle(new GetLatestSessionQuery(UserId, MixEnum.Rise), CancellationToken.None));
    }

    [Fact]
    public async Task APrivatePlayersLatestSessionIsNobodyElses()
    {
        var ctx = new HandlerContext(isPublic: false, viewerId: Guid.NewGuid());

        Assert.Null(await ctx.Handler.Handle(new GetLatestSessionQuery(UserId, MixEnum.Phoenix2), CancellationToken.None));
        ctx.Journal.Verify(j => j.GetLatestSessionGroup(It.IsAny<Guid>(), It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task APrivatePlayersSessionDoesNotOpenByLinkForAnyoneElse()
    {
        var ctx = new HandlerContext(isPublic: false, viewerId: Guid.NewGuid());

        var group = await ctx.Handler.Handle(new GetSessionContainingQuery(UserId, Guid.NewGuid()),
            CancellationToken.None);

        Assert.Null(group);
        ctx.Journal.Verify(j => j.GetSessionGroupContaining(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    private static ScoreJournalEntry Entry(DateTimeOffset at, int score, bool isBroken = false,
        string source = "manual", PhoenixPlate? plate = PhoenixPlate.FairGame, Guid? sessionId = null,
        MixEnum mix = MixEnum.Phoenix)
    {
        return new ScoreJournalEntry(at, source, UserId, ChartId, score, plate, isBroken, mix,
            sessionId);
    }

    private sealed class HandlerContext
    {
        public Mock<IScoreJournalRepository> Journal { get; } = new();
        public Mock<IUserReader> Users { get; } = new();
        public Mock<ICurrentUserAccessor> CurrentUser { get; } = new();
        public Mock<IScoreReader> Scores { get; } = new();
        public SessionFeedHandler Handler { get; }

        public HandlerContext(bool isPublic = true, Guid? viewerId = null)
        {
            Users.Setup(u => u.GetUser(UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UserBuilder().WithId(UserId).WithIsPublic(isPublic).Build());
            if (viewerId is { } viewer)
            {
                CurrentUser.Setup(c => c.IsLoggedIn).Returns(true);
                CurrentUser.Setup(c => c.User).Returns(new UserBuilder().WithId(viewer).Build());
            }
            Scores.Setup(s => s.GetBestXXAttempts(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<BestXXChartAttempt>());
            Handler = new SessionFeedHandler(Journal.Object, Users.Object, CurrentUser.Object, Scores.Object);
        }

        public void GivenGroups(params JournalSessionRows[] groups)
        {
            Journal.Setup(j => j.GetSessionGroups(UserId, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<DateTimeOffset?>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((groups.Length, groups));
        }

        public void GivenHistories(IEnumerable<ScoreJournalEntry> rows)
        {
            Journal.Setup(j => j.GetChartHistories(UserId, It.IsAny<IEnumerable<Guid>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(rows.ToArray());
        }
    }
}

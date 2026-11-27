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
        // Defense in depth behind the page's redirect-to-home.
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
        // One chart's story: broken backfill -> first pass -> upscore -> legacy no-op.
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
        // A pass outranks any break whatever the numbers, so once the chart is passed the record is
        // that pass — beating it is an upscore even though the failed first try scored more.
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
        // "+N over P1" reads this on every row. A play the recently-played list reported, scoring
        // under the record, has to be able to say an earlier pass already reached the bar.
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
        // History and nothing else: it moved no record, so it classifies like any observation,
        // and the row gets what it needs to say how far the run got.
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
        // The breakdown itself rides the row where observed — null on the other row means
        // "not observed", never "all zeroes".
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
        // Phoenix and Phoenix 2 share chart ids, so a returning song's Phoenix 1 journal
        // must not bleed into its first-ever Phoenix 2 play. Errlena's report: charts show
        // "Upscore" (or "Played") on the first Phoenix 2 play. Real case — Yog-Sothoth S23:
        // Phoenix 1 best 961,294, first Phoenix 2 play 949,264.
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
        // The headline symptom: a first Phoenix 2 play that happens to edge out the
        // Phoenix 1 best must not read as an Upscore over that cross-mix score.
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
        // Yog-Sothoth: cleared in Phoenix 1, first play in Phoenix 2 -> New Pass + reclear,
        // the same signal the Discord card carries. Seen for free in the cross-mix history.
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
        // A Phoenix 2-debut song, never cleared in any other mix -> plain New Pass, no badge.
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
        // "Attempt N" is lifetime: plays from earlier sessions count, and so do the plays that never
        // became a record. A Phoenix 1 play on the same chart id does not.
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
    [Trait("Verifies", "SESSION-006")]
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
        // Newest first within the group.
        Assert.Equal(Now, group.Rows[0].OccurredAt);
    }

    [Fact]
    public async Task GroupsCarryEveryStoredSessionFoldedIntoThem()
    {
        // Two imports forty minutes apart are one session. Highlights, milestones and the journal's
        // own session ids all join on the imports, so every one of their ids has to travel.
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
        // Keys and rows are separate reads. A session with nothing left in it has no span to show,
        // and asking it for one would take the page down.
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
        // Each import still sends its own Discord card, and each card links its own import.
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
        // Only an undo removes a stored session's plays, and the page says so rather than guess.
        var ctx = new HandlerContext();

        var group = await ctx.Handler.Handle(new GetSessionContainingQuery(UserId, Guid.NewGuid()),
            CancellationToken.None);

        Assert.Null(group);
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

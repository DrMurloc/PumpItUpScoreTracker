using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

/// <summary>
///     The observation path: what the recent window and the best list's stage breaks become in
///     the journal. Combo and the note-count tripwire are the same code the record path uses,
///     pinned here for the shape they take on an observation.
/// </summary>
public sealed class RecordObservedPlaysHandlerTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid ChartId = Guid.NewGuid();
    private static readonly DateTimeOffset PlayedAt = new(2026, 8, 15, 2, 17, 51, TimeSpan.FromHours(9));

    [Fact]
    [Trait("Verifies", "HISTORY-004")]
    public async Task AStageBreakIsJournaledBrokenScorelessFlaggedAndNeverBest()
    {
        var ctx = new HandlerContext();
        var judgements = new JudgementCounts(244, 5, 2, 1, 110);

        await ctx.Handler.Handle(Command(new RecordObservedPlaysCommand.ObservedPlay(ChartId, null, null, false,
            PlayedAt, judgements, IsStageBroken: true)), CancellationToken.None);

        var entry = Assert.Single(ctx.Written);
        Assert.True(entry.IsStageBroken);
        Assert.True(entry.IsBroken);
        Assert.False(entry.IsBest);
        Assert.Null(entry.Score);
        Assert.Null(entry.Plate);
        Assert.Equal(PlayedAt, entry.OccurredAt);
        Assert.Equal(judgements, entry.Judgements);
    }

    [Fact]
    public async Task ABestListStageBreakArrivesWithNoBreakdownAndIsKeptAsAPlay()
    {
        // The Phoenix 2 best list holds a stage break as a chart's first attempt: a date, no
        // judgement table, a running number we do not keep. What survives is that the play
        // happened.
        var ctx = new HandlerContext();

        await ctx.Handler.Handle(Command(new RecordObservedPlaysCommand.ObservedPlay(ChartId, null, null, true,
            PlayedAt, null, IsStageBroken: true)), CancellationToken.None);

        var entry = Assert.Single(ctx.Written);
        Assert.True(entry.IsStageBroken);
        Assert.Null(entry.Judgements);
        Assert.Null(entry.Score);
    }

    [Fact]
    [Trait("Verifies", "BEST-006")]
    [Trait("Verifies", "HISTORY-001")]
    public async Task AStageBreakWithNothingHitIsAWalkOffAndIsNotWritten()
    {
        var ctx = new HandlerContext();

        await ctx.Handler.Handle(Command(new RecordObservedPlaysCommand.ObservedPlay(ChartId, null, null, true,
            PlayedAt, new JudgementCounts(0, 0, 0, 0, 51), IsStageBroken: true)), CancellationToken.None);

        ctx.Journal.Verify(j => j.AppendObservations(It.IsAny<IReadOnlyList<ScoreJournalEntry>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-004")]
    public async Task AFinishedFailKeepsItsScoreAndGetsNoPlate()
    {
        var ctx = new HandlerContext();

        await ctx.Handler.Handle(Command(new RecordObservedPlaysCommand.ObservedPlay(ChartId, 590032,
            PhoenixPlate.RoughGame, true, PlayedAt, new JudgementCounts(168, 79, 145, 19, 5))), CancellationToken.None);

        var entry = Assert.Single(ctx.Written);
        Assert.False(entry.IsStageBroken);
        Assert.True(entry.IsBroken);
        Assert.Equal((PhoenixScore)590032, entry.Score);
        Assert.Null(entry.Plate);
    }

    [Fact]
    public async Task TheComboIsSolvedAgainstTheCatalogOncePerChart()
    {
        var ctx = new HandlerContext();
        var counts = new JudgementCounts(900, 40, 5, 2, 3);
        var screen = new ScoreScreen(900, 40, 5, 2, 3, 947);
        ctx.GivenNoteCount(ChartId, counts.NoteCount);

        await ctx.Handler.Handle(Command(
            new RecordObservedPlaysCommand.ObservedPlay(ChartId, screen.CalculatePhoenixScore, PhoenixPlate.FairGame,
                false, PlayedAt, counts),
            new RecordObservedPlaysCommand.ObservedPlay(ChartId, screen.CalculatePhoenixScore, PhoenixPlate.FairGame,
                false, PlayedAt.AddMinutes(4), counts)), CancellationToken.None);

        Assert.Equal(2, ctx.Written.Count);
        Assert.All(ctx.Written, e => Assert.Equal(947, e.Judgements!.MaxCombo));
        ctx.Charts.Verify(c => c.GetChart(MixEnum.Phoenix2, ChartId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-006")]
    public async Task APassOnAChartWithNoCountIsSolvedAgainstItsOwnTotalAndABreakIsNot()
    {
        // The catalog has no count for the chart. A pass judges every note, so its own 1,078 is
        // the denominator; the break beside it may have stopped short, so it waits for the catalog.
        var ctx = new HandlerContext();
        var counts = new JudgementCounts(1028, 30, 12, 6, 2);
        var screen = new ScoreScreen(1028, 30, 12, 6, 2, 410);

        await ctx.Handler.Handle(Command(
            new RecordObservedPlaysCommand.ObservedPlay(ChartId, screen.CalculatePhoenixScore, PhoenixPlate.SuperbGame,
                false, PlayedAt, counts),
            new RecordObservedPlaysCommand.ObservedPlay(ChartId, screen.CalculatePhoenixScore, null,
                true, PlayedAt.AddMinutes(4), counts)), CancellationToken.None);

        Assert.Equal(2, ctx.Written.Count);
        Assert.Equal(410, ctx.Written.Single(e => !e.IsBroken).Judgements!.MaxCombo);
        Assert.Null(ctx.Written.Single(e => e.IsBroken).Judgements!.MaxCombo);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-005")]
    public async Task ADisagreementWithTheCatalogLogsOnceAndChangesNothing()
    {
        var ctx = new HandlerContext();
        var counts = new JudgementCounts(900, 40, 5, 2, 3);
        ctx.GivenNoteCount(ChartId, 1000);

        await ctx.Handler.Handle(Command(new RecordObservedPlaysCommand.ObservedPlay(ChartId, 985000,
            PhoenixPlate.FairGame, false, PlayedAt, counts)), CancellationToken.None);

        var entry = Assert.Single(ctx.Written);
        Assert.False(entry.IsBroken);
        Assert.Equal((PhoenixScore)985000, entry.Score);
        Assert.Null(entry.Judgements!.MaxCombo);
        ctx.Logger.Verify(l => l.Log(LogLevel.Warning, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    [Fact]
    public async Task ADriftedChartIsNamedOncePerImportNotOncePerPlay()
    {
        // A window holds several runs of the same song; the drift is one fact about the chart.
        var ctx = new HandlerContext();
        var counts = new JudgementCounts(900, 40, 5, 2, 3);
        ctx.GivenNoteCount(ChartId, 1000);

        await ctx.Handler.Handle(Command(
            new RecordObservedPlaysCommand.ObservedPlay(ChartId, 985000, PhoenixPlate.FairGame, false, PlayedAt,
                counts),
            new RecordObservedPlaysCommand.ObservedPlay(ChartId, 980000, PhoenixPlate.FairGame, false,
                PlayedAt.AddMinutes(4), counts)), CancellationToken.None);

        Assert.Equal(2, ctx.Written.Count);
        ctx.Logger.Verify(l => l.Log(LogLevel.Warning, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    [Fact]
    public async Task AStageBreakIsNotADisagreementWhateverItJudged()
    {
        var ctx = new HandlerContext();
        ctx.GivenNoteCount(ChartId, 1163);

        await ctx.Handler.Handle(Command(new RecordObservedPlaysCommand.ObservedPlay(ChartId, null, null, true,
            PlayedAt, new JudgementCounts(134, 2, 0, 0, 70), IsStageBroken: true)), CancellationToken.None);

        ctx.Logger.Verify(l => l.Log(LogLevel.Warning, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Never);
    }

    // PlayedAt is inside this quarter, so a play judged on its own date lands in it.
    private static readonly SeasonId Season = SeasonId.From(PlayedAt.Year, (PlayedAt.Month - 1) / 3 + 1);

    [Fact]
    [Trait("Verifies", "SEASON-007")]
    public async Task ABrokenRunDoesNotBecomeASeasonalBestForAPlayerWhoOptedOut()
    {
        // Every dated play is journaled either way — a fail is history — but the all-time best list
        // has always filtered breaks out for a player who unticked "record broken scores as your
        // best", and a seasonal best is a best. Without this they collect broken seasonal bests on
        // every chart they have not passed in-window, and each one counts the chart as PLAYED for
        // their seasonal folder completion (D38).
        var ctx = new HandlerContext();
        ctx.GivenNoteCount(ChartId, 1000);

        await ctx.SeasonalHandler.Handle(new RecordObservedPlaysCommand(UserId, MixEnum.Phoenix2,
            ScoreJournalEntry.OfficialImportSource, Guid.NewGuid(),
            new[] { new RecordObservedPlaysCommand.ObservedPlay(ChartId, (PhoenixScore)500_000, null, true, PlayedAt, null) },
            IncludeBroken: false), CancellationToken.None);

        ctx.SeasonRecords.Verify(r => r.UpdateBestAttempt(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<RecordedPhoenixScore>(), It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()), Times.Never);
        // Still journaled: the opt-out governs what counts as a best, not what happened.
        ctx.Journal.Verify(j => j.AppendObservations(
            It.Is<IReadOnlyList<ScoreJournalEntry>>(e => e.Count == 1), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SEASON-007")]
    public async Task ABrokenRunIsASeasonalBestForAPlayerWhoOptedIn()
    {
        var ctx = new HandlerContext();
        ctx.GivenNoteCount(ChartId, 1000);

        await ctx.SeasonalHandler.Handle(new RecordObservedPlaysCommand(UserId, MixEnum.Phoenix2,
            ScoreJournalEntry.OfficialImportSource, Guid.NewGuid(),
            new[] { new RecordObservedPlaysCommand.ObservedPlay(ChartId, (PhoenixScore)500_000, null, true, PlayedAt, null) },
            IncludeBroken: true), CancellationToken.None);

        ctx.SeasonRecords.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix2, UserId,
            It.IsAny<RecordedPhoenixScore>(), Season, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static RecordObservedPlaysCommand Command(params RecordObservedPlaysCommand.ObservedPlay[] plays)
    {
        return new RecordObservedPlaysCommand(UserId, MixEnum.Phoenix2, ScoreJournalEntry.OfficialImportSource,
            Guid.NewGuid(), plays);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-007")]
    public async Task AStageBreakTheLifebarCannotExplainCarriesItsPassCommand()
    {
        // Iolite Sky D21, the owner's own Pass SSS+ run: 806 perfects, one great, four misses,
        // 81% of the way in. The bar was never close to empty.
        var ctx = new HandlerContext();
        ctx.GivenChart(ChartId, 1000, 21);

        await ctx.Handler.Handle(Command(new RecordObservedPlaysCommand.ObservedPlay(ChartId, null, null, false,
            PlayedAt, new JudgementCounts(806, 1, 0, 0, 4), IsStageBroken: true)), CancellationToken.None);

        var entry = Assert.Single(ctx.Written);
        Assert.True(entry.Cause.IsNonLifebarBreak);
        Assert.Equal(PhoenixLetterGrade.SSSPlus, entry.Cause.PassGrade);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-007")]
    public async Task AStageBreakTheLifebarExplainsMakesNoClaim()
    {
        var ctx = new HandlerContext();
        ctx.GivenChart(ChartId, 1100, 21);

        await ctx.Handler.Handle(Command(new RecordObservedPlaysCommand.ObservedPlay(ChartId, null, null, false,
            PlayedAt, new JudgementCounts(451, 5, 2, 1, 61), IsStageBroken: true)), CancellationToken.None);

        var entry = Assert.Single(ctx.Written);
        Assert.False(entry.Cause.IsNonLifebarBreak);
        Assert.Null(entry.Cause.PassPlate);
        Assert.Null(entry.Cause.PassGrade);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-007")]
    public async Task ACoOpStageBreakIsNeverClassified()
    {
        // A co-op chart's Level is the player count, so the life bar the solver would size from
        // it is fabricated. Judgements that would flag on any other chart make no claim here.
        var ctx = new HandlerContext();
        ctx.GivenCoOpChart(ChartId, 1000, playerCount: 2);

        await ctx.Handler.Handle(Command(new RecordObservedPlaysCommand.ObservedPlay(ChartId, null, null, false,
            PlayedAt, new JudgementCounts(806, 1, 0, 0, 4), IsStageBroken: true)), CancellationToken.None);

        var entry = Assert.Single(ctx.Written);
        Assert.False(entry.Cause.IsNonLifebarBreak);
        Assert.False(entry.Cause.IsNamed);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-007")]
    public async Task AFinishedPlayNeverCarriesAStageBreakCause()
    {
        var ctx = new HandlerContext();
        ctx.GivenChart(ChartId, 1000, 21);

        await ctx.Handler.Handle(Command(new RecordObservedPlaysCommand.ObservedPlay(ChartId,
            PhoenixScore.From(994_000), PhoenixPlate.MarvelousGame, false,
            PlayedAt, new JudgementCounts(990, 6, 0, 0, 4))), CancellationToken.None);

        var entry = Assert.Single(ctx.Written);
        Assert.False(entry.Cause.IsNonLifebarBreak);
        Assert.False(entry.Cause.IsNamed);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-008")]
    public async Task ReplaysOfAChartInOneImportAreSolvedTogether()
    {
        // Two runs of one chart in the same window. Alone, the six-miss run guesses SSS and matches
        // Marvelous Game; the replay could only have crossed SSS+ and matches no plate, so the first
        // run is re-solved to the command both share.
        var ctx = new HandlerContext();
        ctx.GivenChart(ChartId, 1000, 26);

        await ctx.Handler.Handle(Command(
            new RecordObservedPlaysCommand.ObservedPlay(ChartId, null, null, false, PlayedAt,
                new JudgementCounts(900, 0, 0, 0, 6), IsStageBroken: true),
            new RecordObservedPlaysCommand.ObservedPlay(ChartId, null, null, false, PlayedAt.AddMinutes(2),
                new JudgementCounts(806, 1, 0, 0, 4), IsStageBroken: true)), CancellationToken.None);

        var resolved = Assert.Single(ctx.Resolved);
        Assert.Equal(PlayedAt, resolved.OccurredAt);
        Assert.Equal(PhoenixLetterGrade.SSSPlus, resolved.Cause.PassGrade);
        Assert.Null(resolved.Cause.PassPlate);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-008")]
    public async Task AReplayResolvesARunTheSessionRecordedEarlier()
    {
        // The session already holds a run of this chart from an earlier window, solved alone as SSS
        // with Marvelous Game. This window's replay settles it on SSS+.
        var ctx = new HandlerContext();
        ctx.GivenChart(ChartId, 1000, 26);
        var command = Command(new RecordObservedPlaysCommand.ObservedPlay(ChartId, null, null, false,
            PlayedAt.AddMinutes(10), new JudgementCounts(806, 1, 0, 0, 4), IsStageBroken: true));
        ctx.Stored.Add(new ScoreJournalEntry(PlayedAt, ScoreJournalEntry.OfficialImportSource, UserId, ChartId,
            null, null, true, MixEnum.Phoenix2, command.SessionId, new JudgementCounts(900, 0, 0, 0, 6), false,
            IsStageBroken: true,
            Cause: new StageBreakCause(true, PhoenixPlate.MarvelousGame, PhoenixLetterGrade.SSS)));

        await ctx.Handler.Handle(command, CancellationToken.None);

        var resolved = Assert.Single(ctx.Resolved);
        Assert.Equal(PlayedAt, resolved.OccurredAt);
        Assert.Equal(PhoenixLetterGrade.SSSPlus, resolved.Cause.PassGrade);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-008")]
    public async Task ASessionlessImportLeavesEachRunItsOwnAnswer()
    {
        var ctx = new HandlerContext();
        ctx.GivenChart(ChartId, 1000, 26);

        await ctx.Handler.Handle(new RecordObservedPlaysCommand(UserId, MixEnum.Phoenix2,
            ScoreJournalEntry.OfficialImportSource, null, new[]
            {
                new RecordObservedPlaysCommand.ObservedPlay(ChartId, null, null, false, PlayedAt,
                    new JudgementCounts(900, 0, 0, 0, 6), IsStageBroken: true),
                new RecordObservedPlaysCommand.ObservedPlay(ChartId, null, null, false, PlayedAt.AddMinutes(2),
                    new JudgementCounts(806, 1, 0, 0, 4), IsStageBroken: true)
            }), CancellationToken.None);

        Assert.Equal(PhoenixLetterGrade.SSS, ctx.Written[0].Cause.PassGrade);
        ctx.Journal.Verify(j => j.GetSessionEntries(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    private sealed class HandlerContext
    {
        public Mock<IScoreJournalRepository> Journal { get; } = new();
        public Mock<IChartRepository> Charts { get; } = new();
        public Mock<ILogger<RecordObservedPlaysHandler>> Logger { get; } = new();
        public List<ScoreJournalEntry> Written { get; } = new();

        /// <summary>Rows the session already held before the command under test.</summary>
        public List<ScoreJournalEntry> Stored { get; } = new();

        public List<(Guid ChartId, DateTimeOffset OccurredAt, StageBreakCause Cause)> Resolved { get; } = new();
        public RecordObservedPlaysHandler Handler { get; }

        public HandlerContext()
        {
            Journal.Setup(j => j.AppendObservations(It.IsAny<IReadOnlyList<ScoreJournalEntry>>(),
                    It.IsAny<CancellationToken>()))
                .Callback<IReadOnlyList<ScoreJournalEntry>, CancellationToken>((entries, _) =>
                    Written.AddRange(entries))
                .Returns(Task.CompletedTask);
            Journal.Setup(j => j.GetSessionEntries(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => Stored.Concat(Written).ToArray());
            Journal.Setup(j => j.SetStageBreakCauses(It.IsAny<Guid>(), It.IsAny<MixEnum>(),
                    It.IsAny<IReadOnlyList<(Guid ChartId, DateTimeOffset OccurredAt, StageBreakCause Cause)>>(),
                    It.IsAny<CancellationToken>()))
                .Callback<Guid, MixEnum, IReadOnlyList<(Guid ChartId, DateTimeOffset OccurredAt, StageBreakCause Cause)>,
                    CancellationToken>((_, _, causes, _) => Resolved.AddRange(causes))
                .Returns(Task.CompletedTask);
            Handler = new RecordObservedPlaysHandler(Journal.Object, new MemoryCache(new MemoryCacheOptions()),
                Charts.Object, SeasonalBests.Inert(), Logger.Object);
            // A second handler whose seasonal writer sees a real, open season, for the facts about
            // what does and does not reach a season's pool.
            SeasonalHandler = new RecordObservedPlaysHandler(Journal.Object,
                new MemoryCache(new MemoryCacheOptions()), Charts.Object,
                SeasonalBests.Over(SeasonRecords, new[] { FakeSeasons.Quarter(Season) }, PlayedAt),
                Logger.Object);
        }

        public RecordObservedPlaysHandler SeasonalHandler { get; }
        public Mock<IPhoenixRecordRepository> SeasonRecords { get; } = new();

        public void GivenNoteCount(Guid chartId, int noteCount)
        {
            GivenChart(chartId, noteCount, 21);
        }

        public void GivenChart(Guid chartId, int noteCount, int level)
        {
            Charts.Setup(c => c.GetChart(MixEnum.Phoenix2, chartId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ChartBuilder().WithId(chartId).WithNoteCount(noteCount)
                    .WithLevel(level).Build());
        }

        public void GivenCoOpChart(Guid chartId, int noteCount, int playerCount)
        {
            Charts.Setup(c => c.GetChart(MixEnum.Phoenix2, chartId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ChartBuilder().WithId(chartId).WithNoteCount(noteCount)
                    .WithType(ChartType.CoOp).WithLevel(playerCount).Build());
        }
    }
}

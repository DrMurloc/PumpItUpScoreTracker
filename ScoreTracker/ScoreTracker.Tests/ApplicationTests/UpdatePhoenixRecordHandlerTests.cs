using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Events;
using ScoreTracker.ScoreLedger.Contracts.Messages;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class UpdatePhoenixRecordHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid ChartId = Guid.NewGuid();

    [Fact]
    [Trait("Verifies", "BATCH-003")]
    public async Task NewClearSavesRecordSchedulesFireAndAddsBatch()
    {
        var ctx = new HandlerContext();
        ctx.Batches.Setup(b => b.AddToBatch(MixEnum.Phoenix, UserId, It.IsAny<DateTime>(), ChartId, true,
            It.IsAny<PhoenixScore?>(), It.IsAny<Guid>())).Returns(true);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.SuperbGame),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix, UserId,
            It.Is<RecordedPhoenixScore>(s => s.ChartId == ChartId && !s.IsBroken
                                             && s.Score == (PhoenixScore)950000
                                             && s.Plate == PhoenixPlate.SuperbGame
                                             && s.RecordedDate == Now),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Scheduler.Verify(s => s.SchedulePublish(
            It.IsAny<DateTime>(),
            It.Is<UpdatePhoenixRecordHandler.TryFireScoreCommand>(m =>
                m.UserId == UserId && m.Mix == MixEnum.Phoenix),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Batches.Verify(b => b.AddToBatch(MixEnum.Phoenix, UserId, It.IsAny<DateTime>(), ChartId, true,
            It.Is<PhoenixScore?>(s => !s.HasValue), It.IsAny<Guid>()), Times.Once);
    }

    [Fact]
    public async Task APlayRecordedIntoASittingSavesTheRecordAndLeavesTheAnnouncementToTheSitting()
    {
        var ctx = new HandlerContext();

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.SuperbGame, KeepBestStats: true, SessionId: Guid.NewGuid(),
                DeferAnnouncement: true),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix, UserId, It.IsAny<RecordedPhoenixScore>(),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Batches.Verify(b => b.AddToBatch(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<DateTime>(),
            It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<PhoenixScore?>(), It.IsAny<Guid>()), Times.Never);
        ctx.Scheduler.Verify(s => s.SchedulePublish(It.IsAny<DateTime>(),
            It.IsAny<UpdatePhoenixRecordHandler.TryFireScoreCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-002")]
    public async Task ABestWhoseTimeAnotherPlayHoldsIsJournaledWhenTheImportFoundIt()
    {
        // A Phoenix 2 best-list card keeps its chart's first-play date as the score improves, so a
        // best whose own play left the recent window arrives wearing the first play's time. The
        // record keeps the card's date; the journal row lands at the import's time instead.
        var ctx = new HandlerContext();
        var firstPlay = Now.AddDays(-6);
        ctx.GivenExistingScore(score: 983934, plate: PhoenixPlate.SuperbGame, isBroken: false);
        ctx.Journal.Setup(j => j.Append(It.Is<ScoreJournalEntry>(e => e.OccurredAt == firstPlay),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(JournalAppend.TimeHeldByAnotherPlay);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 999283,
                Plate: PhoenixPlate.UltimateGame, KeepBestStats: true,
                Source: ScoreJournalEntry.OfficialImportSource, RecordedAt: firstPlay),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix, UserId,
            It.Is<RecordedPhoenixScore>(s => s.Score == (PhoenixScore)999283 && s.RecordedDate == firstPlay),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Journal.Verify(j => j.Append(
            It.Is<ScoreJournalEntry>(e => e.OccurredAt == Now && e.Score == (PhoenixScore)999283),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-002")]
    public async Task ABestWrittenAtItsOwnTimeIsJournaledOnce()
    {
        var ctx = new HandlerContext();
        var playedAt = Now.AddHours(-2);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.SuperbGame, RecordedAt: playedAt),
            CancellationToken.None);

        ctx.Journal.Verify(j => j.Append(It.IsAny<ScoreJournalEntry>(), It.IsAny<CancellationToken>()),
            Times.Once);
        ctx.Journal.Verify(j => j.Append(It.Is<ScoreJournalEntry>(e => e.OccurredAt == playedAt),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BEST-002")]
    [Trait("Verifies", "RECORD-012")]
    public async Task AnImprovedPlateAtALowerScoreIsNotAPersonalBest()
    {
        // The plate leak: this used to write the better plate AND drag the record's score down
        // to the submission's, because the two axes were maxed independently.
        var ctx = new HandlerContext();
        ctx.GivenExistingScore(score: 950000, plate: PhoenixPlate.FairGame, isBroken: false);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 900000,
                Plate: PhoenixPlate.SuperbGame, KeepBestStats: true),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<RecordedPhoenixScore>(), It.IsAny<CancellationToken>()), Times.Never);
        ctx.Journal.Verify(j => j.Append(It.IsAny<ScoreJournalEntry>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BEST-002")]
    public async Task AnImprovedPlateAtTheSameScoreWinsAsATiebreak()
    {
        var ctx = new HandlerContext();
        ctx.GivenExistingScore(score: 950000, plate: PhoenixPlate.FairGame, isBroken: false);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.SuperbGame, KeepBestStats: true),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix, UserId,
            It.Is<RecordedPhoenixScore>(s => s.Score == (PhoenixScore)950000
                                             && s.Plate == PhoenixPlate.SuperbGame),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BEST-002")]
    public async Task AHigherScoreWinsEvenWithAWorsePlate()
    {
        // The whole submission travels together — no axis is preserved from the old record.
        var ctx = new HandlerContext();
        ctx.GivenExistingScore(score: 900000, plate: PhoenixPlate.PerfectGame, isBroken: false);
        ctx.Batches.Setup(b => b.AddToBatch(MixEnum.Phoenix, UserId, It.IsAny<DateTime>(), ChartId, false,
            It.IsAny<PhoenixScore?>(), It.IsAny<Guid>())).Returns(true);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.FairGame, KeepBestStats: true),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix, UserId,
            It.Is<RecordedPhoenixScore>(s => s.Score == (PhoenixScore)950000
                                             && s.Plate == PhoenixPlate.FairGame),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BEST-002")]
    public async Task AHigherBrokenScoreNeverDisplacesAPassingRecord()
    {
        var ctx = new HandlerContext();
        ctx.GivenExistingScore(score: 900000, plate: PhoenixPlate.SuperbGame, isBroken: false);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: true, Score: 950000,
                Plate: PhoenixPlate.SuperbGame, KeepBestStats: true),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<RecordedPhoenixScore>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BEST-005")]
    [Trait("Verifies", "RECORD-005")]
    public async Task ABrokenSubmissionIsStoredWithoutAPlate()
    {
        // The game awards no plate for a failed stage, whatever the caller supplied.
        var ctx = new HandlerContext();

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: true, Score: 250000,
                Plate: PhoenixPlate.RoughGame),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix, UserId,
            It.Is<RecordedPhoenixScore>(s => s.IsBroken && s.Plate == null),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Journal.Verify(j => j.Append(
            It.Is<ScoreJournalEntry>(e => e.IsBroken && e.Plate == null && e.IsBest),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BEST-006")]
    public async Task AWalkOffIsNeverStored()
    {
        // Someone started the song and let it fail out. Nothing judged, nothing kept.
        var ctx = new HandlerContext();

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: true, Score: 0, Plate: null,
                Judgements: new JudgementCounts(0, 0, 0, 0, 0)),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<RecordedPhoenixScore>(), It.IsAny<CancellationToken>()), Times.Never);
        ctx.Journal.Verify(j => j.Append(It.IsAny<ScoreJournalEntry>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "HISTORY-004")]
    public async Task AStageBreakIsJournaledAsAPlayAndNeverRecordedWhateverTheOptIn(bool keepBestStats)
    {
        // The site said the stage broke. Whatever the opt-in and whatever the number on the
        // card, it is history — an observation with no score — and never the record. It touches
        // no batch either: nothing was seated, so there is nothing to announce.
        var ctx = new HandlerContext();
        var playedAt = new DateTimeOffset(2026, 8, 15, 2, 17, 51, TimeSpan.FromHours(9));
        var judgements = new JudgementCounts(244, 5, 2, 1, 110);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: true, Score: 683059, Plate: null,
                KeepBestStats: keepBestStats, Source: ScoreJournalEntry.OfficialImportSource,
                Mix: MixEnum.Phoenix2, RecordedAt: playedAt, Judgements: judgements, IsStageBroken: true),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<RecordedPhoenixScore>(), It.IsAny<CancellationToken>()), Times.Never);
        ctx.Journal.Verify(j => j.Append(It.IsAny<ScoreJournalEntry>(), It.IsAny<CancellationToken>()),
            Times.Never);
        ctx.Journal.Verify(j => j.AppendObservations(
            It.Is<IReadOnlyList<ScoreJournalEntry>>(list => list.Count == 1
                                                          && list[0].IsStageBroken && list[0].IsBroken && !list[0].IsBest
                                                          && list[0].Score == null && list[0].Plate == null
                                                          && list[0].OccurredAt == playedAt
                                                          && list[0].Mix == MixEnum.Phoenix2
                                                          && list[0].ChartId == ChartId
                                                          && Equals(list[0].Judgements, judgements)),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Batches.Verify(b => b.AddToBatch(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<DateTime>(),
            It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<PhoenixScore?>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-006")]
    public async Task AStageBreakNeverCarriesACallerSuppliedCombo()
    {
        // The combo is a function of the score, and a stage break has none — so a value a caller
        // put on the judgements is dropped rather than stored against a play that cannot have one.
        var ctx = new HandlerContext();

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: true, Score: null, Plate: null,
                RecordedAt: Now, Judgements: new JudgementCounts(244, 5, 2, 1, 110, 900),
                IsStageBroken: true),
            CancellationToken.None);

        ctx.Journal.Verify(j => j.AppendObservations(
            It.Is<IReadOnlyList<ScoreJournalEntry>>(list => list.Count == 1
                                                          && list[0].Judgements != null
                                                          && list[0].Judgements!.MaxCombo == null
                                                          && list[0].Judgements!.Perfects == 244),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-001")]
    public async Task AnUndatedStageBreakHasNoPlayKeyAndIsDropped()
    {
        var ctx = new HandlerContext();

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: true, Score: null, Plate: null,
                Judgements: new JudgementCounts(244, 5, 2, 1, 110), IsStageBroken: true),
            CancellationToken.None);

        ctx.Journal.Verify(j => j.AppendObservations(It.IsAny<IReadOnlyList<ScoreJournalEntry>>(),
            It.IsAny<CancellationToken>()), Times.Never);
        ctx.Records.Verify(r => r.UpdateBestAttempt(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<RecordedPhoenixScore>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AStageBreakWithNothingHitIsAWalkOffAndNeverJournaled()
    {
        // 0/0/0/0/51: the life bar draining on a song nobody played. Not even history.
        var ctx = new HandlerContext();

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: true, Score: null, Plate: null,
                RecordedAt: Now, Judgements: new JudgementCounts(0, 0, 0, 0, 51), IsStageBroken: true),
            CancellationToken.None);

        ctx.Journal.Verify(j => j.AppendObservations(It.IsAny<IReadOnlyList<ScoreJournalEntry>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-006")]
    public async Task TheComboIsSolvedAgainstTheCatalogAndStoredWithTheJudgements()
    {
        var ctx = new HandlerContext();
        var counts = new JudgementCounts(900, 40, 5, 2, 3);
        var screen = new ScoreScreen(900, 40, 5, 2, 3, 947);
        ctx.GivenNoteCount(counts.NoteCount);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: screen.CalculatePhoenixScore,
                Plate: PhoenixPlate.FairGame, Judgements: counts),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix, UserId,
            It.Is<RecordedPhoenixScore>(s => s.Judgements != null && s.Judgements.MaxCombo == 947),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Journal.Verify(j => j.Append(
            It.Is<ScoreJournalEntry>(e => e.Judgements != null && e.Judgements.MaxCombo == 947),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Logger.Verify(l => l.Log(LogLevel.Warning, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-005")]
    public async Task AJudgedPlayThatDisagreesWithTheCatalogIsWrittenUnchangedAndLogsOnce()
    {
        // The catalog says 1,000 notes; a pass judged 950. The catalog is write-once and the
        // play is what the site said it was, so nothing is refused, reclassified or rewritten —
        // one warning names the chart so the drift can be found in a query.
        var ctx = new HandlerContext();
        var counts = new JudgementCounts(900, 40, 5, 2, 3);
        ctx.GivenNoteCount(1000);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 985000,
                Plate: PhoenixPlate.FairGame, Judgements: counts),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix, UserId,
            It.Is<RecordedPhoenixScore>(s => !s.IsBroken && s.Score == (PhoenixScore)985000
                                             && s.Judgements != null && s.Judgements.MaxCombo == null
                                             && s.Judgements.NoteCount == 950),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Logger.Verify(l => l.Log(LogLevel.Warning, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BEST-011")]
    public async Task SiteSuppliedRecordedAtAndJudgementsFlowToRecordAndJournal()
    {
        var ctx = new HandlerContext();
        var playedAt = new DateTimeOffset(2026, 7, 17, 23, 15, 58, TimeSpan.FromHours(9));
        var judgements = new JudgementCounts(1100, 14, 1, 1, 14);
        // The catalog has no count for the chart, so the pass is solved against its own 1,130.
        var stored = judgements with { MaxCombo = 430 };

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 978147,
                Plate: PhoenixPlate.FairGame, RecordedAt: playedAt, Judgements: judgements),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix, UserId,
            It.Is<RecordedPhoenixScore>(s => s.RecordedDate == playedAt && Equals(s.Judgements, stored)),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Journal.Verify(j => j.Append(
            It.Is<ScoreJournalEntry>(e => e.OccurredAt == playedAt && Equals(e.Judgements, stored)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ABreakOnAChartWithNoCountStoresNoCombo()
    {
        // A break may have stopped short of the chart's end, so its own total is not the
        // denominator its score was taken over; with no catalog count there is nothing to solve.
        var ctx = new HandlerContext();
        var judgements = new JudgementCounts(1100, 14, 1, 1, 14);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: true, Score: 978147, Plate: null,
                RecordedAt: Now, Judgements: judgements),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix, UserId,
            It.Is<RecordedPhoenixScore>(s => s.IsBroken && Equals(s.Judgements, judgements)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-005")]
    public async Task TheWinningPlaysJudgementsAreTheOnesStored()
    {
        // Judgements decompose one play's score, and the whole submission travels together,
        // so the breakdown that lands is always the incoming play's.
        var ctx = new HandlerContext();
        var incoming = new JudgementCounts(900, 50, 20, 10, 30);
        ctx.GivenExistingScore(score: 900000, plate: PhoenixPlate.FairGame, isBroken: false,
            judgements: new JudgementCounts(1000, 10, 0, 0, 2));

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.SuperbGame, KeepBestStats: true, Judgements: incoming),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix, UserId,
            It.Is<RecordedPhoenixScore>(s => s.Score == (PhoenixScore)950000
                                             && Equals(s.Judgements, incoming)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-005")]
    public async Task ScoreChangeWithoutObservedJudgementsClearsTheOldOnes()
    {
        // A manual up-score has no breakdown; keeping the previous play's counts would
        // mislabel them as the new score's.
        var ctx = new HandlerContext();
        ctx.GivenExistingScore(score: 900000, plate: PhoenixPlate.FairGame, isBroken: false,
            judgements: new JudgementCounts(1000, 10, 0, 0, 2));

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.FairGame),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix, UserId,
            It.Is<RecordedPhoenixScore>(s => s.Score == (PhoenixScore)950000 && s.Judgements == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BEST-003")]
    [Trait("Verifies", "RECORD-005")]
    [Trait("Verifies", "RECORD-012")]
    public async Task WithoutKeepBestStatsOverwritesWithRequestValues()
    {
        // Manual input is authoritative: a deliberate downward correction rewrites the
        // record, journals (it is record history), and never announces.
        var ctx = new HandlerContext();
        ctx.GivenExistingScore(score: 950000, plate: PhoenixPlate.PerfectGame, isBroken: false);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 800000,
                Plate: PhoenixPlate.FairGame, KeepBestStats: false),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix, UserId,
            It.Is<RecordedPhoenixScore>(s => s.Score == (PhoenixScore)800000
                                             && s.Plate == PhoenixPlate.FairGame),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Journal.Verify(j => j.Append(
            It.Is<ScoreJournalEntry>(e => e.Score == (PhoenixScore)800000
                                          && e.Plate == PhoenixPlate.FairGame),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Batches.Verify(b => b.AddToBatch(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<DateTime>(),
            It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<PhoenixScore?>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "UNDO-001")]
    public async Task SessionIdFlowsFromTheBatcherToJournalRecordAndBatch()
    {
        var ctx = new HandlerContext();
        var sessionId = Guid.NewGuid();
        ctx.Batches.Setup(b => b.GetOrExtendSession(MixEnum.Phoenix, UserId,
            ScoreJournalEntry.OfficialImportSource, Now, null)).Returns((sessionId, false));
        ctx.Batches.Setup(b => b.AddToBatch(MixEnum.Phoenix, UserId, It.IsAny<DateTime>(), ChartId, true,
            It.IsAny<PhoenixScore?>(), It.IsAny<Guid>())).Returns(true);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.SuperbGame, Source: ScoreJournalEntry.OfficialImportSource),
            CancellationToken.None);

        ctx.Journal.Verify(j => j.Append(
            It.Is<ScoreJournalEntry>(e => e.SessionId == sessionId),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Batches.Verify(b => b.AddToBatch(MixEnum.Phoenix, UserId, It.IsAny<DateTime>(), ChartId, true,
            It.IsAny<PhoenixScore?>(), sessionId), Times.Once);
        // The record carries the source of its current best (verified = officialImport).
        ctx.Records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix, UserId,
            It.Is<RecordedPhoenixScore>(s => s.Source == ScoreJournalEntry.OfficialImportSource),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExplicitRunIdOnTheCommandReachesTheBatcher()
    {
        var ctx = new HandlerContext();
        var runId = Guid.NewGuid();

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.SuperbGame, SessionId: runId),
            CancellationToken.None);

        ctx.Batches.Verify(b => b.GetOrExtendSession(MixEnum.Phoenix, UserId,
            ScoreJournalEntry.ManualSource, Now, runId), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "UNDO-002")]
    public async Task NoOpSubmissionStillExtendsTheSessionEnvelope()
    {
        // Activity keeps the session alive even when nothing lands.
        var ctx = new HandlerContext();
        ctx.GivenExistingScore(score: 950000, plate: PhoenixPlate.SuperbGame, isBroken: false);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.SuperbGame),
            CancellationToken.None);

        ctx.Batches.Verify(b => b.GetOrExtendSession(MixEnum.Phoenix, UserId,
            ScoreJournalEntry.ManualSource, Now, null), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "UNDO-001")]
    public async Task AMintedSessionIsRecordedOnce()
    {
        var ctx = new HandlerContext();
        var sessionId = Guid.NewGuid();
        ctx.Batches.Setup(b => b.GetOrExtendSession(MixEnum.Phoenix, UserId,
            ScoreJournalEntry.ManualSource, Now, null)).Returns((sessionId, true));

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.SuperbGame),
            CancellationToken.None);

        ctx.Sessions.Verify(s => s.Open(sessionId, UserId, MixEnum.Phoenix, ScoreJournalEntry.ManualSource,
            null, null, Now, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AnAlreadyOpenSessionIsNotRecordedAgain()
    {
        // Only the call that minted the id reports IsNew, so an import posting thousands of
        // scores writes the session row once rather than thousands of times.
        var ctx = new HandlerContext();
        ctx.Batches.Setup(b => b.GetOrExtendSession(MixEnum.Phoenix, UserId,
            ScoreJournalEntry.ManualSource, Now, null)).Returns((Guid.NewGuid(), false));

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.SuperbGame),
            CancellationToken.None);

        ctx.Sessions.Verify(s => s.Open(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<MixEnum>(),
            It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BATCH-005")]
    public async Task PublishedEventCarriesTheBatchSessionId()
    {
        var ctx = new HandlerContext();
        var sessionId = Guid.NewGuid();
        var newChart = Guid.NewGuid();
        ctx.Batches.Setup(b => b.GetFireAt(MixEnum.Phoenix, UserId))
            .Returns(Now.UtcDateTime - TimeSpan.FromSeconds(1));
        ctx.Batches.Setup(b => b.TakeBatch(MixEnum.Phoenix, UserId)).Returns(new PendingScoreBatch(
            MixEnum.Phoenix, new[] { newChart }, new Dictionary<Guid, int>(), sessionId));

        await ctx.Handler.Consume(
            BuildContext(new UpdatePhoenixRecordHandler.TryFireScoreCommand(UserId, MixEnum.Phoenix)));

        ctx.Bus.Verify(b => b.Publish(
            It.Is<PlayerScoresUpdatedEvent>(e => e.SessionId == sessionId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BATCH-002")]
    public async Task NewClearWhenExistingWasBrokenAddsAsNewClearOnly()
    {
        var ctx = new HandlerContext();
        // Existing was broken at the same score → transition to a clear is a new clear,
        // and 950000 < 950000 is false so it is NOT also an upscore.
        ctx.GivenExistingScore(score: 950000, plate: PhoenixPlate.SuperbGame, isBroken: true);
        ctx.Batches.Setup(b => b.AddToBatch(MixEnum.Phoenix, UserId, It.IsAny<DateTime>(), ChartId, true,
            It.IsAny<PhoenixScore?>(), It.IsAny<Guid>())).Returns(true);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.SuperbGame),
            CancellationToken.None);

        ctx.Batches.Verify(b => b.AddToBatch(MixEnum.Phoenix, UserId, It.IsAny<DateTime>(), ChartId, true,
            It.Is<PhoenixScore?>(s => !s.HasValue), It.IsAny<Guid>()), Times.Once);
    }

    [Fact]
    public async Task ClearedWithHigherScoreFromBrokenAddsBothFlags()
    {
        // Broken→clear with a higher score: AddToBatch is called with isNewClear=true AND
        // upscoredFrom=previousScore in a single atomic call. New-clear precedence is
        // resolved inside the accumulator.
        var ctx = new HandlerContext();
        ctx.GivenExistingScore(score: 700000, plate: PhoenixPlate.RoughGame, isBroken: true);
        ctx.Batches.Setup(b => b.AddToBatch(MixEnum.Phoenix, UserId, It.IsAny<DateTime>(), ChartId, true,
            It.IsAny<PhoenixScore?>(), It.IsAny<Guid>())).Returns(true);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.SuperbGame),
            CancellationToken.None);

        ctx.Batches.Verify(b => b.AddToBatch(MixEnum.Phoenix, UserId, It.IsAny<DateTime>(), ChartId, true,
            It.Is<PhoenixScore?>(s => s.HasValue && s.Value == (PhoenixScore)700000), It.IsAny<Guid>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BATCH-002")]
    public async Task UpscoreAddsAsUpscoreOnly()
    {
        var ctx = new HandlerContext();
        ctx.GivenExistingScore(score: 900000, plate: PhoenixPlate.SuperbGame, isBroken: false);
        ctx.Batches.Setup(b => b.AddToBatch(MixEnum.Phoenix, UserId, It.IsAny<DateTime>(), ChartId, false,
            It.IsAny<PhoenixScore?>(), It.IsAny<Guid>())).Returns(true);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 970000,
                Plate: PhoenixPlate.SuperbGame),
            CancellationToken.None);

        ctx.Batches.Verify(b => b.AddToBatch(MixEnum.Phoenix, UserId, It.IsAny<DateTime>(), ChartId, false,
            It.Is<PhoenixScore?>(s => s.HasValue && s.Value == (PhoenixScore)900000), It.IsAny<Guid>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BEST-004")]
    public async Task NoOpSubmissionTouchesNothing()
    {
        // Progress only (owner call): a worse-on-every-axis submission with KeepBestStats
        // leaves the best attempt unchanged — no record write (RecordedDate must not
        // bump), no journal row, no batch. No-ops are noise, not history.
        var ctx = new HandlerContext();
        ctx.GivenExistingScore(score: 950000, plate: PhoenixPlate.PerfectGame, isBroken: false);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: true, Score: 900000,
                Plate: PhoenixPlate.FairGame, KeepBestStats: true),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<RecordedPhoenixScore>(), It.IsAny<CancellationToken>()), Times.Never);
        ctx.Journal.Verify(j => j.Append(It.IsAny<ScoreJournalEntry>(), It.IsAny<CancellationToken>()),
            Times.Never);
        ctx.Batches.Verify(b => b.AddToBatch(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<DateTime>(),
            It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<PhoenixScore?>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BEST-004")]
    [Trait("Verifies", "RECORD-005")]
    public async Task IdenticalResubmissionTouchesNothing()
    {
        // Re-typing the exact stored values (or an import re-scrape past the cutoff)
        // carries no information — nothing is written anywhere.
        var ctx = new HandlerContext();
        ctx.GivenExistingScore(score: 950000, plate: PhoenixPlate.SuperbGame, isBroken: false);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.SuperbGame),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<RecordedPhoenixScore>(), It.IsAny<CancellationToken>()), Times.Never);
        ctx.Journal.Verify(j => j.Append(It.IsAny<ScoreJournalEntry>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-001")]
    public async Task FirstEntryJournalsEvenWhenBroken()
    {
        var ctx = new HandlerContext();

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: true, Score: 700000,
                Plate: PhoenixPlate.RoughGame),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix, UserId,
            It.Is<RecordedPhoenixScore>(s => s.IsBroken && s.Score == (PhoenixScore)700000),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Journal.Verify(j => j.Append(
            It.Is<ScoreJournalEntry>(e => e.IsBroken && e.Score == (PhoenixScore)700000),
            It.IsAny<CancellationToken>()), Times.Once);
        // A broken first entry is journal-worthy but never announces.
        ctx.Batches.Verify(b => b.AddToBatch(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<DateTime>(),
            It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<PhoenixScore?>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task BrokenImprovementJournalsTheNewBrokenBest()
    {
        // Broken 700k -> broken 850k: the record changed, so it journals (a Break
        // improvement). Upscore batching on the raw score comparison is today's
        // behavior and stays.
        var ctx = new HandlerContext();
        ctx.GivenExistingScore(score: 700000, plate: PhoenixPlate.RoughGame, isBroken: true);
        ctx.Batches.Setup(b => b.AddToBatch(MixEnum.Phoenix, UserId, It.IsAny<DateTime>(), ChartId, false,
            It.IsAny<PhoenixScore?>(), It.IsAny<Guid>())).Returns(true);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: true, Score: 850000,
                Plate: PhoenixPlate.RoughGame),
            CancellationToken.None);

        ctx.Records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix, UserId,
            It.Is<RecordedPhoenixScore>(s => s.IsBroken && s.Score == (PhoenixScore)850000),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Journal.Verify(j => j.Append(
            It.Is<ScoreJournalEntry>(e => e.IsBroken && e.Score == (PhoenixScore)850000),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-001")]
    public async Task JournalsSubmissionWithItsDeclaredSource()
    {
        var ctx = new HandlerContext();

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.SuperbGame, Source: ScoreJournalEntry.OfficialImportSource),
            CancellationToken.None);

        ctx.Journal.Verify(j => j.Append(
            It.Is<ScoreJournalEntry>(e => e.Source == ScoreJournalEntry.OfficialImportSource),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task JournalsSubmissionWithItsDeclaredMix()
    {
        var ctx = new HandlerContext();

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.SuperbGame, Mix: MixEnum.Phoenix2),
            CancellationToken.None);

        ctx.Journal.Verify(j => j.Append(
            It.Is<ScoreJournalEntry>(e => e.Mix == MixEnum.Phoenix2),
            It.IsAny<CancellationToken>()), Times.Once);
        // The declared mix rides the whole write path: the best-attempt row lands under it too.
        ctx.Records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix2, UserId,
            It.Is<RecordedPhoenixScore>(s => s.ChartId == ChartId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task JournalsPhoenixMixWhenCommandDoesNotDeclareOne()
    {
        var ctx = new HandlerContext();

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.SuperbGame),
            CancellationToken.None);

        ctx.Journal.Verify(j => j.Append(
            It.Is<ScoreJournalEntry>(e => e.Mix == MixEnum.Phoenix),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BATCH-002")]
    public async Task NoNewClearAndNoUpscoreDoesNotScheduleOrBatch()
    {
        var ctx = new HandlerContext();
        // Existing un-broken with same score → not a new clear, not an upscore.
        ctx.GivenExistingScore(score: 900000, plate: PhoenixPlate.SuperbGame, isBroken: false);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 900000,
                Plate: PhoenixPlate.SuperbGame),
            CancellationToken.None);

        ctx.Batches.Verify(b => b.AddToBatch(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<DateTime>(),
            It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<PhoenixScore?>(), It.IsAny<Guid>()), Times.Never);
        ctx.Scheduler.Verify(s => s.SchedulePublish(
            It.IsAny<DateTime>(),
            It.IsAny<UpdatePhoenixRecordHandler.TryFireScoreCommand>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BATCH-003")]
    public async Task SkipsSchedulingWhenBatchAlreadyActiveButStillAdds()
    {
        var ctx = new HandlerContext();
        // Batch already active: AddToBatch returns false, so the handler must NOT
        // schedule a new fire message — but the call itself must still happen.
        ctx.Batches.Setup(b => b.AddToBatch(MixEnum.Phoenix, UserId, It.IsAny<DateTime>(), ChartId, true,
            It.IsAny<PhoenixScore?>(), It.IsAny<Guid>())).Returns(false);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.SuperbGame),
            CancellationToken.None);

        ctx.Scheduler.Verify(s => s.SchedulePublish(
            It.IsAny<DateTime>(),
            It.IsAny<UpdatePhoenixRecordHandler.TryFireScoreCommand>(),
            It.IsAny<CancellationToken>()), Times.Never);
        ctx.Batches.Verify(b => b.AddToBatch(MixEnum.Phoenix, UserId, It.IsAny<DateTime>(), ChartId, true,
            It.IsAny<PhoenixScore?>(), It.IsAny<Guid>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BATCH-003")]
    public async Task ReschedulesAndDoesNotPublishWhenFireAtIsInTheFuture()
    {
        var ctx = new HandlerContext();
        var fireAt = Now.UtcDateTime + TimeSpan.FromMinutes(1);
        ctx.Batches.Setup(b => b.GetFireAt(MixEnum.Phoenix, UserId)).Returns(fireAt);

        await ctx.Handler.Consume(
            BuildContext(new UpdatePhoenixRecordHandler.TryFireScoreCommand(UserId, MixEnum.Phoenix)));

        // Reschedule must use a small (+5s) buffer, NOT +2min — the latter compounds on
        // every retry and starves active players.
        ctx.Scheduler.Verify(s => s.SchedulePublish(
            fireAt + TimeSpan.FromSeconds(5),
            It.Is<UpdatePhoenixRecordHandler.TryFireScoreCommand>(m =>
                m.UserId == UserId && m.Mix == MixEnum.Phoenix),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Bus.Verify(b => b.Publish(It.IsAny<PlayerScoresUpdatedEvent>(),
            It.IsAny<CancellationToken>()), Times.Never);
        ctx.Batches.Verify(b => b.TakeBatch(It.IsAny<MixEnum>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BATCH-003")]
    public async Task TakesBatchAndPublishesWhenFireAtHasBeenReached()
    {
        var ctx = new HandlerContext();
        var fireAt = Now.UtcDateTime - TimeSpan.FromSeconds(1); // already past
        var newCharts = new[] { Guid.NewGuid() };
        var upscored = new Dictionary<Guid, int> { { Guid.NewGuid(), 900000 } };
        ctx.Batches.Setup(b => b.GetFireAt(MixEnum.Phoenix, UserId)).Returns(fireAt);
        ctx.Batches.Setup(b => b.TakeBatch(MixEnum.Phoenix, UserId))
            .Returns(new PendingScoreBatch(MixEnum.Phoenix, newCharts, upscored));

        await ctx.Handler.Consume(
            BuildContext(new UpdatePhoenixRecordHandler.TryFireScoreCommand(UserId, MixEnum.Phoenix)));

        ctx.Bus.Verify(b => b.Publish(
            It.Is<PlayerScoresUpdatedEvent>(e => e.UserId == UserId
                                                && e.Mix == MixEnum.Phoenix
                                                && e.Changes.Count(c => c.IsNewPass) == newCharts.Length
                                                && e.Changes.Count(c => !c.IsNewPass) == upscored.Count),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Scheduler.Verify(s => s.SchedulePublish(
            It.IsAny<DateTime>(),
            It.IsAny<UpdatePhoenixRecordHandler.TryFireScoreCommand>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BATCH-005")]
    public async Task DualPublishesFatContractEventCarryingScoreFacts()
    {
        var ctx = new HandlerContext();
        var newChart = Guid.NewGuid();
        var upscoredChart = Guid.NewGuid();
        ctx.Batches.Setup(b => b.GetFireAt(MixEnum.Phoenix, UserId))
            .Returns(Now.UtcDateTime - TimeSpan.FromSeconds(1));
        ctx.Batches.Setup(b => b.TakeBatch(MixEnum.Phoenix, UserId)).Returns(new PendingScoreBatch(
            MixEnum.Phoenix, new[] { newChart }, new Dictionary<Guid, int> { { upscoredChart, 900000 } }));
        ctx.Records.Setup(r => r.GetRecordedScores(MixEnum.Phoenix, UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new RecordedPhoenixScore(newChart, 985000, PhoenixPlate.ExtremeGame, false, Now),
                new RecordedPhoenixScore(upscoredChart, 950000, PhoenixPlate.FairGame, false, Now)
            });

        await ctx.Handler.Consume(
            BuildContext(new UpdatePhoenixRecordHandler.TryFireScoreCommand(UserId, MixEnum.Phoenix)));

        ctx.Bus.Verify(b => b.Publish(
            It.Is<PlayerScoresUpdatedEvent>(e =>
                e.UserId == UserId
                && e.OccurredAt == Now
                && e.SchemaVersion == PlayerScoresUpdatedEvent.CurrentSchemaVersion
                && e.EventId != Guid.Empty
                && e.Mix == MixEnum.Phoenix
                && e.Changes.Count == 2
                && e.Changes.Single(c => c.ChartId == newChart).IsNewPass
                && e.Changes.Single(c => c.ChartId == newChart).NewScore == 985000
                && e.Changes.Single(c => c.ChartId == newChart).Plate == "ExtremeGame"
                && !e.Changes.Single(c => c.ChartId == upscoredChart).IsNewPass
                && e.Changes.Single(c => c.ChartId == upscoredChart).OldScore == 900000
                && e.Changes.Single(c => c.ChartId == upscoredChart).NewScore == 950000),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task TryFireNoOpsWhenBatchAlreadyDrained()
    {
        // GetFireAt returns null = the batch was already drained by a concurrent
        // TryFire or the Hangfire flush. Consumer must not crash, must not publish,
        // must not reschedule.
        var ctx = new HandlerContext();
        ctx.Batches.Setup(b => b.GetFireAt(MixEnum.Phoenix, UserId)).Returns((DateTime?)null);

        await ctx.Handler.Consume(
            BuildContext(new UpdatePhoenixRecordHandler.TryFireScoreCommand(UserId, MixEnum.Phoenix)));

        ctx.Bus.Verify(b => b.Publish(It.IsAny<PlayerScoresUpdatedEvent>(),
            It.IsAny<CancellationToken>()), Times.Never);
        ctx.Scheduler.Verify(s => s.SchedulePublish(
            It.IsAny<DateTime>(),
            It.IsAny<UpdatePhoenixRecordHandler.TryFireScoreCommand>(),
            It.IsAny<CancellationToken>()), Times.Never);
        ctx.Batches.Verify(b => b.TakeBatch(It.IsAny<MixEnum>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task TryFireNoOpsWhenAnotherDrainTookTheBatchBetweenGetAndTake()
    {
        // FireAt is past (so we proceed to TakeBatch), but TakeBatch returns null
        // because another consumer drained between our GetFireAt and TakeBatch.
        var ctx = new HandlerContext();
        var fireAt = Now.UtcDateTime - TimeSpan.FromSeconds(1);
        ctx.Batches.Setup(b => b.GetFireAt(MixEnum.Phoenix, UserId)).Returns(fireAt);
        ctx.Batches.Setup(b => b.TakeBatch(MixEnum.Phoenix, UserId)).Returns((PendingScoreBatch?)null);

        await ctx.Handler.Consume(
            BuildContext(new UpdatePhoenixRecordHandler.TryFireScoreCommand(UserId, MixEnum.Phoenix)));

        ctx.Bus.Verify(b => b.Publish(It.IsAny<PlayerScoresUpdatedEvent>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BATCH-003")]
    public async Task PhoenixAndPhoenix2SubmissionsBatchSeparatelyAndEventsCarryTheirMix()
    {
        var ctx = new HandlerContext();
        var phoenixChart = Guid.NewGuid();
        var phoenix2Chart = Guid.NewGuid();
        ctx.Batches.Setup(b => b.AddToBatch(It.IsAny<MixEnum>(), UserId, It.IsAny<DateTime>(),
            It.IsAny<Guid>(), true, It.IsAny<PhoenixScore?>(), It.IsAny<Guid>())).Returns(true);

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(phoenixChart, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.SuperbGame),
            CancellationToken.None);
        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(phoenix2Chart, IsBroken: false, Score: 960000,
                Plate: PhoenixPlate.SuperbGame, Mix: MixEnum.Phoenix2),
            CancellationToken.None);

        // Each mix accumulates in its own batch and schedules its own drain message.
        ctx.Batches.Verify(b => b.AddToBatch(MixEnum.Phoenix, UserId, It.IsAny<DateTime>(), phoenixChart,
            true, It.Is<PhoenixScore?>(s => !s.HasValue), It.IsAny<Guid>()), Times.Once);
        ctx.Batches.Verify(b => b.AddToBatch(MixEnum.Phoenix2, UserId, It.IsAny<DateTime>(), phoenix2Chart,
            true, It.Is<PhoenixScore?>(s => !s.HasValue), It.IsAny<Guid>()), Times.Once);
        ctx.Scheduler.Verify(s => s.SchedulePublish(It.IsAny<DateTime>(),
            It.Is<UpdatePhoenixRecordHandler.TryFireScoreCommand>(m =>
                m.UserId == UserId && m.Mix == MixEnum.Phoenix),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Scheduler.Verify(s => s.SchedulePublish(It.IsAny<DateTime>(),
            It.Is<UpdatePhoenixRecordHandler.TryFireScoreCommand>(m =>
                m.UserId == UserId && m.Mix == MixEnum.Phoenix2),
            It.IsAny<CancellationToken>()), Times.Once);

        // Draining each batch publishes a PlayerScoresUpdatedEvent stamped with that
        // batch's mix, reading bests from that mix's ledger slice.
        var fireAt = Now.UtcDateTime - TimeSpan.FromSeconds(1);
        ctx.Batches.Setup(b => b.GetFireAt(MixEnum.Phoenix, UserId)).Returns(fireAt);
        ctx.Batches.Setup(b => b.GetFireAt(MixEnum.Phoenix2, UserId)).Returns(fireAt);
        ctx.Batches.Setup(b => b.TakeBatch(MixEnum.Phoenix, UserId))
            .Returns(new PendingScoreBatch(MixEnum.Phoenix, new[] { phoenixChart },
                new Dictionary<Guid, int>()));
        ctx.Batches.Setup(b => b.TakeBatch(MixEnum.Phoenix2, UserId))
            .Returns(new PendingScoreBatch(MixEnum.Phoenix2, new[] { phoenix2Chart },
                new Dictionary<Guid, int>()));

        await ctx.Handler.Consume(
            BuildContext(new UpdatePhoenixRecordHandler.TryFireScoreCommand(UserId, MixEnum.Phoenix)));
        await ctx.Handler.Consume(
            BuildContext(new UpdatePhoenixRecordHandler.TryFireScoreCommand(UserId, MixEnum.Phoenix2)));

        ctx.Bus.Verify(b => b.Publish(
            It.Is<PlayerScoresUpdatedEvent>(e => e.Mix == MixEnum.Phoenix
                                                && e.Changes.Single().ChartId == phoenixChart),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Bus.Verify(b => b.Publish(
            It.Is<PlayerScoresUpdatedEvent>(e => e.Mix == MixEnum.Phoenix2
                                                && e.Changes.Single().ChartId == phoenix2Chart),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Records.Verify(r => r.GetRecordedScores(MixEnum.Phoenix2, UserId,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    ///     The Phoenix store is not where a legacy score lives, so a legacy submission is refused
    ///     rather than written somewhere no legacy read path consults. Two surfaces did exactly
    ///     this for months and the rows were invisible until someone went looking in SQL.
    /// </summary>
    [Theory]
    [InlineData(MixEnum.XX)]
    [InlineData(MixEnum.Prime2)]
    [InlineData(MixEnum.FirstDanceFloor)]
    [Trait("Verifies", "BATCH-001")]
    public async Task ALegacyMixIsRefusedByThePhoenixRecordPath(MixEnum mix)
    {
        var ctx = new HandlerContext();

        await Assert.ThrowsAsync<WrongScoringModelException>(() => ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 232208, Plate: null, Mix: mix),
            CancellationToken.None));

        ctx.Records.Verify(r => r.UpdateBestAttempt(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<RecordedPhoenixScore>(), It.IsAny<CancellationToken>()), Times.Never);
        ctx.Journal.Verify(j => j.Append(It.IsAny<ScoreJournalEntry>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    ///     Refused before the session envelope opens — a rejected submission must not leave a
    ///     session behind for a play that was never recorded.
    /// </summary>
    [Fact]
    [Trait("Verifies", "UNDO-002")]
    public async Task ARefusedLegacySubmissionOpensNoSession()
    {
        var ctx = new HandlerContext();

        await Assert.ThrowsAsync<WrongScoringModelException>(() => ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 232208, Plate: null,
                Mix: MixEnum.Prime2),
            CancellationToken.None));

        ctx.Batches.Verify(b => b.GetOrExtendSession(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<string>(), It.IsAny<DateTimeOffset>(), It.IsAny<Guid?>()), Times.Never);
        ctx.Sessions.Verify(s => s.Open(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<MixEnum>(),
            It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-008")]
    public async Task AJudgedStageBreakResolvesTheSessionsEarlierRunOfTheChart()
    {
        // The session already holds a six-miss run of this chart, solved alone as SSS with Marvelous
        // Game. The best list's stage break could only have crossed SSS+, so the earlier run is
        // re-solved to the command both share.
        var ctx = new HandlerContext();
        ctx.Charts.Setup(c => c.GetChart(MixEnum.Phoenix2, ChartId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartBuilder().WithId(ChartId).WithNoteCount(1000).WithLevel(26).Build());
        var earlier = Now.AddMinutes(-10);
        ctx.Stored.Add(new ScoreJournalEntry(earlier, ScoreJournalEntry.OfficialImportSource, UserId, ChartId,
            null, null, true, MixEnum.Phoenix2, Guid.Empty, new JudgementCounts(900, 0, 0, 0, 6), false,
            IsStageBroken: true,
            Cause: new StageBreakCause(true, PhoenixPlate.MarvelousGame, PhoenixLetterGrade.SSS)));

        await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: true, Score: null, Plate: null,
                Source: ScoreJournalEntry.OfficialImportSource, Mix: MixEnum.Phoenix2, RecordedAt: Now,
                Judgements: new JudgementCounts(806, 1, 0, 0, 4), IsStageBroken: true),
            CancellationToken.None);

        var resolved = Assert.Single(ctx.Resolved);
        Assert.Equal(earlier, resolved.OccurredAt);
        Assert.Equal(PhoenixLetterGrade.SSSPlus, resolved.Cause.PassGrade);
        Assert.Null(resolved.Cause.PassPlate);
    }

    [Fact]
    [Trait("Verifies", "BATCH-002")]
    public async Task AFirstPassHandsBackANewPass()
    {
        var ctx = new HandlerContext();

        var result = await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000, Plate: PhoenixPlate.FairGame),
            CancellationToken.None);

        Assert.Equal(new ScoreSaveResult(ChartId, ScoreSaveChange.NewPass), result);
    }

    [Fact]
    public async Task AHigherPassHandsBackTheScoreItReplaced()
    {
        var ctx = new HandlerContext();
        ctx.GivenExistingScore(score: 950000, plate: PhoenixPlate.FairGame, isBroken: false);

        var result = await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 970000, Plate: PhoenixPlate.FairGame,
                KeepBestStats: true),
            CancellationToken.None);

        Assert.Equal(new ScoreSaveResult(ChartId, ScoreSaveChange.Upscore, 950000), result);
    }

    [Fact]
    [Trait("Verifies", "BATCH-002")]
    public async Task APassOverAHigherScoringBreakIsANewPassNotAnUpscore()
    {
        var ctx = new HandlerContext();
        ctx.GivenExistingScore(score: 900000, plate: PhoenixPlate.RoughGame, isBroken: true);

        var result = await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000, Plate: PhoenixPlate.FairGame,
                KeepBestStats: true),
            CancellationToken.None);

        Assert.Equal(ScoreSaveChange.NewPass, result.Change);
        Assert.Null(result.UpscoredFrom);
    }

    [Fact]
    public async Task AScoreThatDidNotBeatTheRecordHandsBackNothing()
    {
        var ctx = new HandlerContext();
        ctx.GivenExistingScore(score: 990000, plate: PhoenixPlate.SuperbGame, isBroken: false);

        var result = await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000, Plate: PhoenixPlate.FairGame,
                KeepBestStats: true),
            CancellationToken.None);

        Assert.Equal(ScoreSaveChange.None, result.Change);
    }

    [Fact]
    [Trait("Verifies", "BATCH-002")]
    public async Task AScoreThatOnlyMovedThePlateHandsBackNothing()
    {
        // Journaled, and deliberately never announced — the batch never carried it either.
        var ctx = new HandlerContext();
        ctx.GivenExistingScore(score: 950000, plate: PhoenixPlate.FairGame, isBroken: false);

        var result = await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
                Plate: PhoenixPlate.SuperbGame, KeepBestStats: true),
            CancellationToken.None);

        Assert.Equal(ScoreSaveChange.None, result.Change);
        ctx.Journal.Verify(j => j.Append(It.IsAny<ScoreJournalEntry>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BATCH-001")]
    public async Task ASaveTheCallerAnnouncesHandsBackItsChangeAndStaysOutOfTheBatch()
    {
        var ctx = new HandlerContext();

        var result = await ctx.Handler.Handle(
            new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000, Plate: PhoenixPlate.FairGame,
                KeepBestStats: true, Source: ScoreJournalEntry.OfficialImportSource, SessionId: Guid.NewGuid(),
                DeferAnnouncement: true),
            CancellationToken.None);

        Assert.Equal(ScoreSaveChange.NewPass, result.Change);
        ctx.Batches.Verify(b => b.AddToBatch(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<DateTime>(),
            It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<PhoenixScore?>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BATCH-007")]
    public async Task AnImportsAnnouncementIsOneEventCarryingItsChangesAndTheTitlesItFound()
    {
        var ctx = new HandlerContext();
        var session = Guid.NewGuid();
        var passed = Guid.NewGuid();
        var raised = Guid.NewGuid();
        ctx.GivenRecords(passed, raised);

        await ctx.Handler.Handle(new AnnounceScoreChangesCommand(UserId, MixEnum.Phoenix, session, new[]
        {
            new ScoreSaveResult(passed, ScoreSaveChange.NewPass),
            new ScoreSaveResult(raised, ScoreSaveChange.Upscore, 930000),
            new ScoreSaveResult(Guid.NewGuid(), ScoreSaveChange.None)
        }, new[] { "Title A" }), CancellationToken.None);

        ctx.Bus.Verify(b => b.Publish(It.Is<PlayerScoresUpdatedEvent>(e =>
            e.UserId == UserId && e.SessionId == session && e.Changes.Count == 2 &&
            e.Changes.Single(c => c.ChartId == passed).IsNewPass &&
            e.Changes.Single(c => c.ChartId == raised).OldScore == 930000 &&
            e.TitlesFound!.Single() == "Title A"), It.IsAny<CancellationToken>()), Times.Once);
        ctx.Sessions.Verify(s => s.Touch(session, Now, 1, 1, It.IsAny<CancellationToken>()), Times.Once);
        ctx.Bus.Verify(b => b.Publish(It.IsAny<TitlesDetectedEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BATCH-007")]
    public async Task AScoreTypedInWhileTheImportSavedRidesTheImportsAnnouncement()
    {
        // Two announcements for one player at once would each read the other's charts as already held,
        // and a title both crossed would be announced twice.
        var ctx = new HandlerContext();
        var session = Guid.NewGuid();
        var typed = Guid.NewGuid();
        var imported = Guid.NewGuid();
        ctx.GivenRecords(typed, imported);
        ctx.Batches.Setup(b => b.TakeBatch(MixEnum.Phoenix, UserId))
            .Returns(new PendingScoreBatch(MixEnum.Phoenix, new[] { typed }, new Dictionary<Guid, int>(),
                Guid.NewGuid()));

        await ctx.Handler.Handle(new AnnounceScoreChangesCommand(UserId, MixEnum.Phoenix, session,
            new[] { new ScoreSaveResult(imported, ScoreSaveChange.NewPass) }), CancellationToken.None);

        ctx.Bus.Verify(b => b.Publish(It.Is<PlayerScoresUpdatedEvent>(e =>
                e.SessionId == session && e.Changes.Select(c => c.ChartId).OrderBy(id => id)
                    .SequenceEqual(new[] { typed, imported }.OrderBy(id => id))),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BATCH-008")]
    public async Task AnImportThatChangedNothingSendsItsTitlesOnTheirOwnAndIsDone()
    {
        var ctx = new HandlerContext();
        var session = Guid.NewGuid();

        await ctx.Handler.Handle(new AnnounceScoreChangesCommand(UserId, MixEnum.Phoenix2, session,
            new[] { new ScoreSaveResult(Guid.NewGuid(), ScoreSaveChange.None) }, new[] { "Title A" }),
            CancellationToken.None);

        ctx.Bus.Verify(b => b.Publish(It.IsAny<PlayerScoresUpdatedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
        ctx.Bus.Verify(b => b.Publish(It.Is<TitlesDetectedEvent>(e =>
            e.UserId == UserId && e.Mix == MixEnum.Phoenix2 && e.SessionId == session &&
            e.TitlesFound.Single() == "Title A"), It.IsAny<CancellationToken>()), Times.Once);
        ctx.Sessions.Verify(s => s.MarkProcessed(session, Now, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BATCH-008")]
    public async Task AnImportWithNothingNewAndNoTitlesPublishesNothing()
    {
        var ctx = new HandlerContext();
        var session = Guid.NewGuid();

        await ctx.Handler.Handle(new AnnounceScoreChangesCommand(UserId, MixEnum.Phoenix, session,
            Array.Empty<ScoreSaveResult>()), CancellationToken.None);

        ctx.Bus.Verify(b => b.Publish(It.IsAny<PlayerScoresUpdatedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
        ctx.Bus.Verify(b => b.Publish(It.IsAny<TitlesDetectedEvent>(), It.IsAny<CancellationToken>()), Times.Never);
        ctx.Sessions.Verify(s => s.MarkProcessed(session, Now, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BATCH-006")]
    public async Task DrainingAnUploadsBatchMakesItDueAndHandsTheDrainToTheBus()
    {
        var ctx = new HandlerContext();
        ctx.Batches.Setup(b => b.MakeDue(MixEnum.Phoenix, UserId, Now.UtcDateTime)).Returns(true);

        await ctx.Handler.Handle(new DrainScoreBatchCommand(UserId, MixEnum.Phoenix), CancellationToken.None);

        ctx.Bus.Verify(b => b.Publish(It.Is<UpdatePhoenixRecordHandler.TryFireScoreCommand>(m =>
            m.UserId == UserId && m.Mix == MixEnum.Phoenix), It.IsAny<CancellationToken>()), Times.Once);
        // Nothing is taken here: the batch stays for the drain, so a lost drain still has the timer.
        ctx.Batches.Verify(b => b.TakeBatch(It.IsAny<MixEnum>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task DrainingWithNoOpenBatchDoesNothing()
    {
        var ctx = new HandlerContext();

        await ctx.Handler.Handle(new DrainScoreBatchCommand(UserId, MixEnum.Phoenix), CancellationToken.None);

        ctx.Bus.Verify(b => b.Publish(It.IsAny<UpdatePhoenixRecordHandler.TryFireScoreCommand>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    private sealed class HandlerContext
    {
        public Mock<IPhoenixRecordRepository> Records { get; } = new();
        public Mock<ICurrentUserAccessor> CurrentUser { get; } = new();
        public Mock<IDateTimeOffsetAccessor> DateTime { get; } = FakeDateTime.At(Now);
        public Mock<IBus> Bus { get; } = new();
        public Mock<IMessageScheduler> Scheduler { get; } = new();
        public Mock<IPlayerScoreBatchAccumulator> Batches { get; } = new();
        public Mock<IScoreJournalRepository> Journal { get; } = new();
        public Mock<IScoreSessionRepository> Sessions { get; } = new();
        public Mock<IChartRepository> Charts { get; } = new();
        public Mock<ILogger<UpdatePhoenixRecordHandler>> Logger { get; } = new();

        /// <summary>
        ///     A real cache, not a mock: it is an in-process dictionary rather than a boundary, and
        ///     the limbo-board eviction is only observable by reading it back.
        /// </summary>
        public MemoryCache Cache { get; } = new(new MemoryCacheOptions());

        /// <summary>The session's journal rows: what it held before the command, plus what the command observed.</summary>
        public List<ScoreJournalEntry> Stored { get; } = new();

        public List<(Guid ChartId, DateTimeOffset OccurredAt, StageBreakCause Cause)> Resolved { get; } = new();

        public UpdatePhoenixRecordHandler Handler { get; }

        public HandlerContext()
        {
            CurrentUser.SetupGet(u => u.User).Returns(new UserBuilder().WithId(UserId).Build());
            Journal.Setup(j => j.AppendObservations(It.IsAny<IReadOnlyList<ScoreJournalEntry>>(),
                    It.IsAny<CancellationToken>()))
                .Callback<IReadOnlyList<ScoreJournalEntry>, CancellationToken>((entries, _) =>
                    Stored.AddRange(entries))
                .Returns(Task.CompletedTask);
            Journal.Setup(j => j.GetSessionEntries(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => Stored.ToArray());
            Journal.Setup(j => j.SetStageBreakCauses(It.IsAny<Guid>(), It.IsAny<MixEnum>(),
                    It.IsAny<IReadOnlyList<(Guid ChartId, DateTimeOffset OccurredAt, StageBreakCause Cause)>>(),
                    It.IsAny<CancellationToken>()))
                .Callback<Guid, MixEnum, IReadOnlyList<(Guid ChartId, DateTimeOffset OccurredAt, StageBreakCause Cause)>,
                    CancellationToken>((_, _, causes, _) => Resolved.AddRange(causes))
                .Returns(Task.CompletedTask);
            Handler = new UpdatePhoenixRecordHandler(Records.Object, CurrentUser.Object, DateTime.Object,
                Bus.Object, Scheduler.Object, Batches.Object, Journal.Object, Sessions.Object, Cache,
                Charts.Object, SeasonalBests.Inert(Records), Logger.Object);
        }

        /// <summary>The catalog's note count for the chart under test, as the write path reads it.</summary>
        public void GivenNoteCount(int noteCount)
        {
            Charts.Setup(c => c.GetChart(MixEnum.Phoenix, ChartId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ChartBuilder().WithId(ChartId).WithNoteCount(noteCount).Build());
        }

        /// <summary>The records an announcement reads its "after" state from.</summary>
        public void GivenRecords(params Guid[] chartIds)
        {
            Records.Setup(r => r.GetRecordedScores(It.IsAny<MixEnum>(), UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(chartIds.Select(id =>
                    new RecordedPhoenixScore(id, 960000, PhoenixPlate.FairGame, false, Now)).ToArray());
        }

        public void GivenExistingScore(PhoenixScore score, PhoenixPlate plate, bool isBroken,
            JudgementCounts? judgements = null)
        {
            Records.Setup(r => r.GetRecordedScore(MixEnum.Phoenix, UserId, ChartId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new RecordedPhoenixScore(ChartId, score, plate, isBroken,
                    Now - TimeSpan.FromDays(1), Judgements: judgements));
        }
    }

    private static ConsumeContext<T> BuildContext<T>(T message) where T : class
    {
        var ctx = new Mock<ConsumeContext<T>>();
        ctx.SetupGet(c => c.Message).Returns(message);
        ctx.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return ctx.Object;
    }

    /// <summary>
    ///     The sweep hands the accumulator one deadline and takes whatever it says is due, then
    ///     announces each. Which batches qualify is the accumulator's decision, under its own gate.
    /// </summary>
    [Fact]
    [Trait("Verifies", "BATCH-012")]
    public async Task FlushDrainsDueBatchesAndPublishesPlayerScoreUpdated()
    {
        var ctx = new HandlerContext();
        var newUser = Guid.NewGuid();
        var upscoreUser = Guid.NewGuid();
        var newChart = Guid.NewGuid();
        var upscoreChart = Guid.NewGuid();
        ctx.Batches.Setup(b => b.TakeDueBatches(It.IsAny<DateTime>())).Returns(new[]
        {
            new DueScoreBatch(newUser,
                new PendingScoreBatch(MixEnum.Phoenix, new[] { newChart }, new Dictionary<Guid, int>())),
            new DueScoreBatch(upscoreUser,
                new PendingScoreBatch(MixEnum.Phoenix, Array.Empty<Guid>(),
                    new Dictionary<Guid, int> { { upscoreChart, 850000 } }))
        });

        await ctx.Handler.Consume(BuildContext(new FlushOverdueScoreBatchesCommand()));

        ctx.Bus.Verify(b => b.Publish(
            It.Is<PlayerScoresUpdatedEvent>(e => e.UserId == newUser
                                                 && e.Changes.Count == 1
                                                 && e.Changes.Single(c => c.IsNewPass).ChartId == newChart),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Bus.Verify(b => b.Publish(
            It.Is<PlayerScoresUpdatedEvent>(e => e.UserId == upscoreUser
                                                 && e.Changes.Any(c => !c.IsNewPass && c.ChartId == upscoreChart)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    ///     The deadline handed over is the batch's own, minus the slack a scheduled drain gets —
    ///     so a batch inside that slack is left to the drain that is already on its way.
    /// </summary>
    [Fact]
    [Trait("Verifies", "BATCH-012")]
    public async Task FlushAsksForBatchesDueBeforeTheDrainBuffer()
    {
        var ctx = new HandlerContext();
        ctx.Batches.Setup(b => b.TakeDueBatches(It.IsAny<DateTime>()))
            .Returns(Array.Empty<DueScoreBatch>());

        await ctx.Handler.Consume(BuildContext(new FlushOverdueScoreBatchesCommand()));

        ctx.Batches.Verify(b => b.TakeDueBatches(Now.UtcDateTime - ScoreBatchPolicy.DrainBuffer), Times.Once);
    }

    /// <summary>
    ///     ⚠ The journal-replay half must run after this one, never beside it: both are in scope
    ///     for the same sessions on the tick that matters, and a session stays unprocessed until
    ///     its capture chain ends — so a concurrent replay would announce the batch a second time.
    /// </summary>
    [Fact]
    [Trait("Verifies", "BATCH-012")]
    public async Task FlushPublishesTheFlushedEventSoTheReplayHalfRunsAfterIt()
    {
        var ctx = new HandlerContext();
        ctx.Batches.Setup(b => b.TakeDueBatches(It.IsAny<DateTime>()))
            .Returns(Array.Empty<DueScoreBatch>());

        await ctx.Handler.Consume(BuildContext(new FlushOverdueScoreBatchesCommand()));

        ctx.Bus.Verify(b => b.Publish(It.Is<OverdueScoreBatchesFlushedEvent>(e => e.FlushedAt == Now),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BATCH-012")]
    public async Task FlushAnnouncesNothingWhenNoBatchesAreDue()
    {
        var ctx = new HandlerContext();
        ctx.Batches.Setup(b => b.TakeDueBatches(It.IsAny<DateTime>()))
            .Returns(Array.Empty<DueScoreBatch>());

        await ctx.Handler.Consume(BuildContext(new FlushOverdueScoreBatchesCommand()));

        ctx.Bus.Verify(b => b.Publish(It.IsAny<PlayerScoresUpdatedEvent>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BATCH-007")]
    public async Task ARunClaimsTheOpenTypedBatchAsSaveResults()
    {
        // A score typed in just before an import began: claimed, it is announced with the run rather than
        // on its own timer in the middle of it.
        var ctx = new HandlerContext();
        var passed = Guid.NewGuid();
        var raised = Guid.NewGuid();
        ctx.Batches.Setup(b => b.TakeBatch(MixEnum.Phoenix2, UserId)).Returns(new PendingScoreBatch(MixEnum.Phoenix2,
            new[] { passed }, new Dictionary<Guid, int> { [raised] = 900000 }, Guid.NewGuid()));

        var claimed = await ctx.Handler.Handle(new ClaimScoreBatchCommand(UserId, MixEnum.Phoenix2), CancellationToken.None);

        Assert.Contains(new ScoreSaveResult(passed, ScoreSaveChange.NewPass), claimed);
        Assert.Contains(new ScoreSaveResult(raised, ScoreSaveChange.Upscore, 900000), claimed);
        Assert.Equal(2, claimed.Count);
    }

    [Fact]
    public async Task NothingOpenMeansNothingClaimed()
    {
        var ctx = new HandlerContext();

        Assert.Empty(await ctx.Handler.Handle(new ClaimScoreBatchCommand(UserId, MixEnum.Phoenix2), CancellationToken.None));
    }
}

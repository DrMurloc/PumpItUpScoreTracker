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

    [Theory]
    [Trait("Verifies", "NUMBERS-008")]
    [InlineData(null, 950000)]
    [InlineData(940000, 950000)]
    [InlineData(960000, 950000)]
    public async Task ASavedRecordSaysTheStoredScoresChangedEvenWhenNothingIsAnnounced(int? before, int saved)
    {
        var ctx = new HandlerContext();
        if (before != null) ctx.GivenExistingScore(before.Value, PhoenixPlate.SuperbGame, isBroken: false);

        await ctx.Handler.Handle(new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: saved,
            Plate: PhoenixPlate.SuperbGame), CancellationToken.None);

        ctx.Bus.Verify(b => b.Publish(new StoredScoresChangedEvent(UserId, MixEnum.Phoenix),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-008")]
    public async Task AScoreThatChangesNothingSaysNothing()
    {
        var ctx = new HandlerContext();
        ctx.GivenExistingScore(950000, PhoenixPlate.SuperbGame, isBroken: false);

        await ctx.Handler.Handle(new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: false, Score: 950000,
            Plate: PhoenixPlate.SuperbGame), CancellationToken.None);

        ctx.Bus.Verify(b => b.Publish(It.IsAny<StoredScoresChangedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-008")]
    public async Task AStageBreakKeptAsAPlaySaysTheStoredScoresChanged()
    {
        var ctx = new HandlerContext();

        await ctx.Handler.Handle(new UpdatePhoenixBestAttemptCommand(ChartId, IsBroken: true, Score: null,
            Plate: null, RecordedAt: Now.AddMinutes(-5), IsStageBroken: true), CancellationToken.None);

        Assert.Single(ctx.Stored);
        ctx.Bus.Verify(b => b.Publish(new StoredScoresChangedEvent(UserId, MixEnum.Phoenix),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-002")]
    public async Task ABestWhoseTimeAnotherPlayHoldsIsJournaledWhenTheImportFoundIt()
    {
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
        ctx.Batches.Verify(b => b.AddToBatch(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<DateTime>(),
            It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<PhoenixScore?>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task BrokenImprovementJournalsTheNewBrokenBest()
    {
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
        var fireAt = Now.UtcDateTime - TimeSpan.FromSeconds(1);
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

        public MemoryCache Cache { get; } = new(new MemoryCacheOptions());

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

        public void GivenNoteCount(int noteCount)
        {
            Charts.Setup(c => c.GetChart(MixEnum.Phoenix, ChartId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ChartBuilder().WithId(ChartId).WithNoteCount(noteCount).Build());
        }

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

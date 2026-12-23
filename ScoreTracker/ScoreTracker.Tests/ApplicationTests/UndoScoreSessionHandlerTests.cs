using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Moq;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class UndoScoreSessionHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 3, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset AfterFloor = new(2026, 8, 2, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid SessionId = Guid.NewGuid();
    private static readonly Guid ChartA = Guid.NewGuid();
    private static readonly Guid ChartB = Guid.NewGuid();

    private readonly Mock<IBus> _bus = new();
    private readonly Mock<IScoreJournalRepository> _journal = new();
    private readonly Mock<IPhoenixRecordRepository> _records = new();
    private readonly Mock<IScoreSessionRepository> _sessions = new();
    private readonly Mock<IPlayerScoreBatchAccumulator> _batches = new();

    private UndoScoreSessionHandler Build(Mock<ISeasonReader>? seasons = null)
    {
        return new UndoScoreSessionHandler(_sessions.Object, _journal.Object, _records.Object,
            (seasons ?? FakeSeasons.None()).Object, FakeDateTime.At(Now).Object, _bus.Object, _batches.Object);
    }

    private static ScoreSessionRecord Session(DateTimeOffset startedAt, Guid? owner = null)
    {
        return Session(startedAt, MixEnum.Phoenix, owner);
    }

    private static ScoreSessionRecord Session(DateTimeOffset startedAt, MixEnum mix, Guid? owner = null)
    {
        return new ScoreSessionRecord(SessionId, owner ?? UserId, mix,
            ScoreJournalEntry.OfficialImportSource, "SHIRONEKO", "2", startedAt, startedAt, 2, 1, 1);
    }

    private static ScoreJournalEntry Play(Guid chartId, int score, Guid? sessionId, int minute)
    {
        return PlayIn(MixEnum.Phoenix, chartId, score, sessionId, minute);
    }

    private static ScoreJournalEntry PlayIn(MixEnum mix, Guid chartId, int score, Guid? sessionId, int minute)
    {
        return new ScoreJournalEntry(AfterFloor.AddMinutes(minute), ScoreJournalEntry.OfficialImportSource,
            UserId, chartId, (PhoenixScore)score, null, false, mix, sessionId);
    }

    private void GivenSession(ScoreSessionRecord session)
    {
        _sessions.Setup(s => s.Get(SessionId, It.IsAny<CancellationToken>())).ReturnsAsync(session);
    }

    private void GivenPlays(IReadOnlyList<ScoreJournalEntry> inSession, IReadOnlyList<ScoreJournalEntry> survivors)
    {
        _journal.Setup(j => j.GetSessionEntries(UserId, SessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inSession);
        _journal.Setup(j => j.GetChartHistories(UserId, It.IsAny<IEnumerable<Guid>>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(survivors);
    }

    private static readonly SeasonId Summer = SeasonId.From(2026, 3);

    [Fact]
    [Trait("Verifies", "UNDO-011")]
    public async Task TheSeasonsRowIsRebuiltFromTheSurvivingPlaysInsideItsWindow()
    {
        GivenSession(Session(AfterFloor, MixEnum.Phoenix2));
        GivenPlays(new[] { PlayIn(MixEnum.Phoenix2, ChartA, 950_000, SessionId, 10) },
            new[] { PlayIn(MixEnum.Phoenix2, ChartA, 910_000, null, 1) });

        await Build(FakeSeasons.Of(Summer)).Handle(new UndoScoreSessionCommand(UserId, SessionId),
            CancellationToken.None);

        _records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix2, UserId,
            It.Is<RecordedPhoenixScore>(s => s.ChartId == ChartA && s.Score == (PhoenixScore)910_000),
            Summer, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "UNDO-011")]
    public async Task AChartWithNothingLeftInTheWindowLosesItsSeasonRowToo()
    {
        GivenSession(Session(AfterFloor, MixEnum.Phoenix2));
        GivenPlays(new[] { PlayIn(MixEnum.Phoenix2, ChartB, 912_000, SessionId, 10) },
            Array.Empty<ScoreJournalEntry>());

        await Build(FakeSeasons.Of(Summer)).Handle(new UndoScoreSessionCommand(UserId, SessionId),
            CancellationToken.None);

        _records.Verify(r => r.DeleteRecord(MixEnum.Phoenix2, UserId, ChartB, Summer, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "UNDO-011")]
    public async Task UndoingAPhoenixOneSessionTouchesNoSeasonAtAll()
    {
        GivenSession(Session(AfterFloor));
        GivenPlays(new[] { Play(ChartA, 950_000, SessionId, 10) },
            new[] { Play(ChartA, 910_000, null, 1) });

        await Build(FakeSeasons.Of(Summer)).Handle(new UndoScoreSessionCommand(UserId, SessionId),
            CancellationToken.None);

        _records.Verify(r => r.UpdateBestAttempt(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<RecordedPhoenixScore>(), It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()), Times.Never);
        _records.Verify(r => r.DeleteRecord(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "UNDO-011")]
    public async Task TheReplayNeverSeatsAHandTypedScoreInASeasonsPool()
    {
        GivenSession(Session(AfterFloor, MixEnum.Phoenix2));
        var manual = new ScoreJournalEntry(AfterFloor.AddMinutes(2), ScoreJournalEntry.ManualSource,
            UserId, ChartA, (PhoenixScore)700_000, null, false, MixEnum.Phoenix2, null);
        GivenPlays(new[] { PlayIn(MixEnum.Phoenix2, ChartA, 950_000, SessionId, 10) },
            new[] { PlayIn(MixEnum.Phoenix2, ChartA, 910_000, null, 1), manual });

        await Build(FakeSeasons.Of(Summer)).Handle(new UndoScoreSessionCommand(UserId, SessionId),
            CancellationToken.None);

        _records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix2, UserId,
            It.Is<RecordedPhoenixScore>(s => s.Score == (PhoenixScore)910_000), Summer,
            It.IsAny<CancellationToken>()), Times.Once);
        _records.Verify(r => r.UpdateBestAttempt(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.Is<RecordedPhoenixScore>(s => s.Score == (PhoenixScore)700_000), It.IsAny<SeasonId>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "UNDO-011")]
    public async Task ARowTheWindowCouldNotHaveProducedIsLeftStandingRatherThanDeleted()
    {
        GivenSession(Session(AfterFloor, MixEnum.Phoenix2));
        GivenPlays(new[] { PlayIn(MixEnum.Phoenix2, ChartB, 912_000, SessionId, 10) },
            Array.Empty<ScoreJournalEntry>());
        _records.Setup(r => r.GetRecordedScore(MixEnum.Phoenix2, UserId, ChartB, Summer,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RecordedPhoenixScore(ChartB, (PhoenixScore)985_000, null, false,
                new DateTimeOffset(2025, 4, 1, 0, 0, 0, TimeSpan.Zero), ScoreJournalEntry.OfficialImportSource));

        await Build(FakeSeasons.Of(Summer)).Handle(new UndoScoreSessionCommand(UserId, SessionId),
            CancellationToken.None);

        _records.Verify(r => r.DeleteRecord(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<Guid>(),
            Summer, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "UNDO-011")]
    public async Task AnUndoNeverReachesBackPastASeal()
    {
        GivenSession(Session(AfterFloor));
        GivenPlays(new[] { Play(ChartA, 950_000, SessionId, 10) },
            new[] { Play(ChartA, 910_000, null, 1) });

        await Build(FakeSeasons.WithSealed(new[] { Summer }, new[] { Summer }))
            .Handle(new UndoScoreSessionCommand(UserId, SessionId), CancellationToken.None);

        _records.Verify(r => r.UpdateBestAttempt(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<RecordedPhoenixScore>(), It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()), Times.Never);
        _records.Verify(r => r.DeleteRecord(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "UNDO-010")]
    public async Task AChartWithAnEarlierPlayIsRestoredToIt()
    {
        GivenSession(Session(AfterFloor));
        GivenPlays(new[] { Play(ChartA, 950_000, SessionId, 10) },
            new[] { Play(ChartA, 910_000, null, 1) });

        var result = await Build().Handle(new UndoScoreSessionCommand(UserId, SessionId), CancellationToken.None);

        Assert.Equal(ScoreSessionUndoOutcome.Undone, result.Outcome);
        Assert.Equal(1, result.ChartsRestored);
        Assert.Equal(0, result.ChartsRemoved);
        _records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix, UserId,
            It.Is<RecordedPhoenixScore>(s => s.ChartId == ChartA && s.Score == (PhoenixScore)910_000),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "UNDO-010")]
    public async Task TheOtherMixesScoreIsNeverReplayedIntoThisMixsRecord()
    {
        GivenSession(Session(AfterFloor, MixEnum.Phoenix2));
        GivenPlays(new[] { PlayIn(MixEnum.Phoenix2, ChartA, 855_000, SessionId, 10) },
            new[] { PlayIn(MixEnum.Phoenix, ChartA, 995_000, null, 1) });

        var result = await Build().Handle(new UndoScoreSessionCommand(UserId, SessionId), CancellationToken.None);

        Assert.Equal(0, result.ChartsRestored);
        Assert.Equal(1, result.ChartsRemoved);
        _records.Verify(r => r.DeleteRecord(MixEnum.Phoenix2, UserId, ChartA, It.IsAny<CancellationToken>()),
            Times.Once);
        _records.Verify(r => r.UpdateBestAttempt(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<RecordedPhoenixScore>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "UNDO-010")]
    public async Task AChartTheSessionWasFirstToTouchIsRemovedEntirely()
    {
        GivenSession(Session(AfterFloor));
        GivenPlays(new[] { Play(ChartB, 912_000, SessionId, 10) }, Array.Empty<ScoreJournalEntry>());

        var result = await Build().Handle(new UndoScoreSessionCommand(UserId, SessionId), CancellationToken.None);

        Assert.Equal(0, result.ChartsRestored);
        Assert.Equal(1, result.ChartsRemoved);
        _records.Verify(r => r.DeleteRecord(MixEnum.Phoenix, UserId, ChartB, It.IsAny<CancellationToken>()),
            Times.Once);
        _records.Verify(r => r.UpdateBestAttempt(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<RecordedPhoenixScore>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "UNDO-012")]
    [Trait("Verifies", "UNDO-013")]
    public async Task TheSessionRowAndItsProgressionRecordsGoToo()
    {
        GivenSession(Session(AfterFloor));
        GivenPlays(new[] { Play(ChartA, 950_000, SessionId, 10) },
            new[] { Play(ChartA, 910_000, null, 1) });

        await Build().Handle(new UndoScoreSessionCommand(UserId, SessionId), CancellationToken.None);

        _journal.Verify(j => j.DeleteSession(UserId, SessionId, It.IsAny<CancellationToken>()), Times.Once);
        _sessions.Verify(s => s.Delete(SessionId, It.IsAny<CancellationToken>()), Times.Once);
        _batches.Verify(b => b.ForgetSession(UserId, MixEnum.Phoenix, SessionId,
            It.Is<IReadOnlyCollection<Guid>>(charts => charts.SequenceEqual(new[] { ChartA }))), Times.Once);
        _bus.Verify(b => b.Publish(It.Is<ScoreSessionUndoneEvent>(e =>
            e.UserId == UserId && e.SessionId == SessionId && e.Mix == MixEnum.Phoenix),
            It.IsAny<CancellationToken>()), Times.Once);
        _bus.Verify(b => b.Publish(It.Is<PlayerScoresUpdatedEvent>(e => e.UserId == UserId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-008")]
    public async Task AnUndoSaysTheStoredScoresChangedOnTheSessionsMix()
    {
        GivenSession(Session(AfterFloor, MixEnum.Phoenix2));
        GivenPlays(new[] { PlayIn(MixEnum.Phoenix2, ChartA, 950_000, SessionId, 10) },
            Array.Empty<ScoreJournalEntry>());

        await Build().Handle(new UndoScoreSessionCommand(UserId, SessionId), CancellationToken.None);

        _bus.Verify(b => b.Publish(new StoredScoresChangedEvent(UserId, MixEnum.Phoenix2),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "UNDO-007")]
    public async Task ASessionBelongingToSomebodyElseIsNotFound()
    {
        GivenSession(Session(AfterFloor, Guid.NewGuid()));

        var result = await Build().Handle(new UndoScoreSessionCommand(UserId, SessionId), CancellationToken.None);

        Assert.Equal(ScoreSessionUndoOutcome.NotFound, result.Outcome);
        _journal.Verify(j => j.DeleteSession(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "UNDO-007")]
    public async Task AMissingSessionIsNotFound()
    {
        _sessions.Setup(s => s.Get(SessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ScoreSessionRecord?)null);

        var result = await Build().Handle(new UndoScoreSessionCommand(UserId, SessionId), CancellationToken.None);

        Assert.Equal(ScoreSessionUndoOutcome.NotFound, result.Outcome);
    }

    [Fact]
    [Trait("Verifies", "UNDO-007")]
    public async Task ASessionOlderThanTheFloorRefusesRatherThanGuessing()
    {
        GivenSession(Session(ScoreSessionRecord.UndoFloor.AddDays(-1)));

        var result = await Build().Handle(new UndoScoreSessionCommand(UserId, SessionId), CancellationToken.None);

        Assert.Equal(ScoreSessionUndoOutcome.TooOld, result.Outcome);
        _journal.Verify(j => j.DeleteSession(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<CancellationToken>()), Times.Never);
        _sessions.Verify(s => s.Delete(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "UNDO-010")]
    public async Task PlaysFromOtherSessionsSurviveAndCanWin()
    {
        GivenSession(Session(AfterFloor));
        GivenPlays(new[] { Play(ChartA, 950_000, SessionId, 10) },
            new[] { Play(ChartA, 910_000, null, 1), Play(ChartA, 985_000, Guid.NewGuid(), 40) });

        await Build().Handle(new UndoScoreSessionCommand(UserId, SessionId), CancellationToken.None);

        _records.Verify(r => r.UpdateBestAttempt(MixEnum.Phoenix, UserId,
            It.Is<RecordedPhoenixScore>(s => s.Score == (PhoenixScore)985_000),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Contracts.Events;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class SittingSagaTests
{
    private const string Source = "api:watcher-grab";
    private static readonly DateTimeOffset Now = new(2026, 9, 23, 18, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.NewGuid();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IMessageScheduler> _scheduler = new();
    private readonly Mock<IScoreSessionRepository> _sessions = new();
    private readonly Mock<IChartRepository> _charts = new();

    public SittingSagaTests()
    {
        _sessions.Setup(s => s.GetOpenSittings(It.IsAny<Guid>(), It.IsAny<MixEnum>(), It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<OpenSitting>());
    }

    private SittingSaga Saga()
    {
        return new SittingSaga(_sessions.Object, _mediator.Object, _scheduler.Object, FakeDateTime.At(Now).Object,
            new SittingGate(), _charts.Object, NullLogger<SittingSaga>.Instance);
    }

    private static RecordObservedPlaysCommand.ObservedPlay Judged(Guid chartId, JudgementCounts counts,
        bool isBroken = false)
    {
        return new RecordObservedPlaysCommand.ObservedPlay(chartId, 950000, isBroken ? null : PhoenixPlate.SuperbGame,
            isBroken, Now.AddMinutes(-1), counts);
    }

    private void GivenRiseChart(Guid chartId, int? noteCount)
    {
        _charts.Setup(c => c.GetChart(MixEnum.Rise, chartId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartBuilder().WithId(chartId).WithNoteCount(noteCount).Build());
    }

    private static RecordObservedPlaysCommand.ObservedPlay Play(DateTimeOffset playedAt, bool isBroken = false)
    {
        return new RecordObservedPlaysCommand.ObservedPlay(Guid.NewGuid(), 950000, PhoenixPlate.SuperbGame,
            isBroken, playedAt, null);
    }

    private static RecordSittingPlaysCommand Record(bool recordBrokenAsBest = false,
        params RecordObservedPlaysCommand.ObservedPlay[] plays)
    {
        return new RecordSittingPlaysCommand(UserId, MixEnum.Rise, Source, plays, recordBrokenAsBest);
    }

    private static RecordSittingPlaysCommand RecordOn(MixEnum mix, params RecordObservedPlaysCommand.ObservedPlay[] plays)
    {
        return new RecordSittingPlaysCommand(UserId, mix, Source, plays, false);
    }

    private static ScoreSessionRecord Sitting(Guid id, TimeSpan quietFor, int newCount = 0,
        DateTimeOffset? processedAt = null, MixEnum mix = MixEnum.Rise)
    {
        return new ScoreSessionRecord(id, UserId, mix, Source, null, null, Now.AddHours(-1),
            Now - quietFor, newCount, newCount, 0, processedAt);
    }

    private static ConsumeContext<T> ContextOf<T>(T message) where T : class
    {
        var context = new Mock<ConsumeContext<T>>();
        context.SetupGet(c => c.Message).Returns(message);
        context.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return context.Object;
    }

    [Fact]
    [Trait("Verifies", "BATCH-001")]
    [Trait("Verifies", "BEST-003")]
    [Trait("Verifies", "PLAYAPI-014")]
    public async Task AFirstPlayOpensASittingAndRecordsUnderItWithoutTheTwoMinuteBatch()
    {
        var opened = Guid.Empty;
        _sessions.Setup(s => s.Open(It.IsAny<Guid>(), UserId, MixEnum.Rise, Source, null, null, Now,
                It.IsAny<CancellationToken>()))
            .Callback<Guid, Guid, MixEnum, string, string?, string?, DateTimeOffset, CancellationToken>(
                (id, _, _, _, _, _, _, _) => opened = id)
            .Returns(Task.CompletedTask);
        var play = Play(Now.AddMinutes(-1));

        await Saga().Handle(Record(false, play), CancellationToken.None);

        Assert.NotEqual(Guid.Empty, opened);
        _mediator.Verify(m => m.Send(It.Is<UpdatePhoenixBestAttemptCommand>(c =>
            c.ChartId == play.ChartId && c.SessionId == opened && c.DeferAnnouncement && c.KeepBestStats
            && c.RecordedAt == play.PlayedAt && c.Mix == MixEnum.Rise && c.Source == Source),
            It.IsAny<CancellationToken>()), Times.Once);
        _mediator.Verify(m => m.Send(It.Is<RecordObservedPlaysCommand>(c =>
            c.SessionId == opened && c.Plays.Single() == play), It.IsAny<CancellationToken>()), Times.Once);
        _sessions.Verify(s => s.TouchArrival(opened, Now, It.IsAny<CancellationToken>()), Times.Once);
        _scheduler.Verify(s => s.SchedulePublish(
            Now.UtcDateTime + ScoreBatchPolicy.SittingQuietWindow(MixEnum.Rise) + ScoreBatchPolicy.DrainBuffer,
            It.Is<SittingSaga.CloseSittingCommand>(c => c.SessionId == opened && c.UserId == UserId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CATALOG-010")]
    [Trait("Verifies", "PLAYAPI-015")]
    public async Task AJudgedPassOnAChartWithNoCountTeachesItBeforeAnythingIsWritten()
    {
        var chartId = Guid.NewGuid();
        GivenRiseChart(chartId, null);
        var sendsBeforeLearning = -1;
        _charts.Setup(c => c.UpdateNoteCount(MixEnum.Rise, chartId, 1078, It.IsAny<CancellationToken>()))
            .Callback(() => sendsBeforeLearning = _mediator.Invocations.Count)
            .Returns(Task.CompletedTask);

        await Saga().Handle(Record(false, Judged(chartId, new JudgementCounts(1028, 30, 12, 6, 2))),
            CancellationToken.None);

        _charts.Verify(c => c.UpdateNoteCount(MixEnum.Rise, chartId, 1078, It.IsAny<CancellationToken>()),
            Times.Once);
        Assert.Equal(0, sendsBeforeLearning);
        _mediator.Verify(m => m.Send(It.Is<RecordObservedPlaysCommand>(c => c.Plays.Single().ChartId == chartId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    ///     A Perfect Game scores 1,000,000 whatever its total, so a misread count would pass the
    ///     score check; a break may have stopped short; a play read off a song list has no counts.
    /// </summary>
    [Theory]
    [InlineData("perfect game")]
    [InlineData("break")]
    [InlineData("no judgments")]
    [Trait("Verifies", "PLAYAPI-015")]
    public async Task APerfectGameABreakOrAPlayWithoutJudgmentsTeachesNothing(string play)
    {
        var chartId = Guid.NewGuid();
        GivenRiseChart(chartId, null);
        var observed = play switch
        {
            "perfect game" => Judged(chartId, new JudgementCounts(446, 0, 0, 0, 0)),
            "break" => Judged(chartId, new JudgementCounts(1028, 30, 12, 6, 2), isBroken: true),
            _ => Play(Now.AddMinutes(-1)) with { ChartId = chartId }
        };

        await Saga().Handle(Record(true, observed), CancellationToken.None);

        _charts.Verify(c => c.UpdateNoteCount(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<int>(),
            It.IsAny<CancellationToken>()), Times.Never);
        _mediator.Verify(m => m.Send(It.IsAny<RecordObservedPlaysCommand>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CATALOG-010")]
    [Trait("Verifies", "PLAYAPI-015")]
    public async Task AChartThatHasACountKeepsIt()
    {
        var chartId = Guid.NewGuid();
        GivenRiseChart(chartId, 1100);

        await Saga().Handle(Record(false, Judged(chartId, new JudgementCounts(1028, 30, 12, 6, 2))),
            CancellationToken.None);

        _charts.Verify(c => c.UpdateNoteCount(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<int>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CATALOG-010")]
    [Trait("Verifies", "PLAYAPI-015")]
    public async Task TheFirstTeachingPassOnAChartIsTheOneUsed()
    {
        var chartId = Guid.NewGuid();
        GivenRiseChart(chartId, null);

        await Saga().Handle(Record(false,
                Judged(chartId, new JudgementCounts(446, 0, 0, 0, 0)),
                Judged(chartId, new JudgementCounts(1028, 30, 12, 6, 2)) with { PlayedAt = Now.AddMinutes(-3) },
                Judged(chartId, new JudgementCounts(1030, 30, 12, 6, 2)) with { PlayedAt = Now.AddMinutes(-2) }),
            CancellationToken.None);

        _charts.Verify(c => c.UpdateNoteCount(MixEnum.Rise, chartId, 1078, It.IsAny<CancellationToken>()),
            Times.Once);
        _charts.Verify(c => c.UpdateNoteCount(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsNotIn(1078),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task APlayWithinTheGapJoinsTheOpenSitting()
    {
        var open = Guid.NewGuid();
        _sessions.Setup(s => s.GetOpenSittings(UserId, MixEnum.Rise,
                Now - ScoreBatchPolicy.SittingQuietWindow(MixEnum.Rise), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new OpenSitting(open, Now.AddMinutes(-40), Now.AddMinutes(-4)) });

        await Saga().Handle(Record(false, Play(Now.AddMinutes(-1))), CancellationToken.None);

        _sessions.Verify(s => s.Open(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<MixEnum>(), It.IsAny<string>(),
            It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _mediator.Verify(m => m.Send(It.Is<RecordObservedPlaysCommand>(c => c.SessionId == open),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BEST-008")]
    [Trait("Verifies", "PLAYAPI-014")]
    public async Task ABreakIsJournaledButOnlySeatedForAPlayerWhoSeatsBreaks()
    {
        var broken = Play(Now.AddMinutes(-2), isBroken: true);

        await Saga().Handle(Record(false, broken), CancellationToken.None);

        _mediator.Verify(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _mediator.Verify(m => m.Send(It.Is<RecordObservedPlaysCommand>(c => c.Plays.Single() == broken
            && !c.IncludeBroken), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PLAYAPI-017")]
    public async Task AQuietSittingIsReplayedFromTheJournalAndAnnounced()
    {
        var id = Guid.NewGuid();
        _sessions.Setup(s => s.Get(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Sitting(id, ScoreBatchPolicy.SittingQuietWindow(MixEnum.Rise)));
        _sessions.Setup(s => s.GetLastPlayedAt(UserId, id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Now.AddMinutes(-16));

        await Saga().Consume(ContextOf(new SittingSaga.CloseSittingCommand(UserId, MixEnum.Rise, id)));

        _mediator.Verify(m => m.Send(It.Is<ReplaySessionCommand>(c =>
                c.SessionId == id && c.UserId == UserId && c.Announce),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PLAYAPI-019")]
    public async Task ASittingWhoseLastPlayIsMoreThanADayOldRecordsWithoutACard()
    {
        var id = Guid.NewGuid();
        _sessions.Setup(s => s.Get(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Sitting(id, ScoreBatchPolicy.SittingQuietWindow(MixEnum.Rise)));
        _sessions.Setup(s => s.GetLastPlayedAt(UserId, id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Now.AddDays(-2));

        await Saga().Consume(ContextOf(new SittingSaga.CloseSittingCommand(UserId, MixEnum.Rise, id)));

        _mediator.Verify(m => m.Send(It.Is<ReplaySessionCommand>(c => c.SessionId == id && !c.Announce),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PLAYAPI-017")]
    public async Task ACloseThatFindsANewerArrivalLeavesTheSittingOpen()
    {
        var id = Guid.NewGuid();
        _sessions.Setup(s => s.Get(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Sitting(id, TimeSpan.FromMinutes(4)));

        await Saga().Consume(ContextOf(new SittingSaga.CloseSittingCommand(UserId, MixEnum.Rise, id)));

        _mediator.Verify(m => m.Send(It.IsAny<ReplaySessionCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BATCH-011")]
    [Trait("Verifies", "PLAYAPI-019")]
    public async Task ASittingAlreadyReplayedOrAnnouncedIsNeverAnnouncedAgain()
    {
        var replayed = Guid.NewGuid();
        var announced = Guid.NewGuid();
        _sessions.Setup(s => s.Get(replayed, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Sitting(replayed, TimeSpan.FromHours(1), newCount: 3));
        _sessions.Setup(s => s.Get(announced, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Sitting(announced, TimeSpan.FromHours(1), processedAt: Now.AddMinutes(-30)));

        await Saga().Consume(ContextOf(new SittingSaga.CloseSittingCommand(UserId, MixEnum.Rise, replayed)));
        await Saga().Consume(ContextOf(new SittingSaga.CloseSittingCommand(UserId, MixEnum.Rise, announced)));

        _mediator.Verify(m => m.Send(It.IsAny<ReplaySessionCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BATCH-010")]
    [Trait("Verifies", "PLAYAPI-020")]
    public async Task TheSweepClosesSittingsWhoseScheduledCloseWasLost()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        _sessions.Setup(s => s.ListOverdueSittings(It.IsAny<IReadOnlyCollection<MixEnum>>(),
                It.IsAny<DateTimeOffset>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ScoreSessionRecord>());
        _sessions.Setup(s => s.ListOverdueSittings(
                It.Is<IReadOnlyCollection<MixEnum>>(m => m.Contains(MixEnum.Rise)),
                Now - ScoreBatchPolicy.SittingOverdueAfter(MixEnum.Rise), 25, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Sitting(first, TimeSpan.FromHours(6)), Sitting(second, TimeSpan.FromHours(5)) });
        _sessions.Setup(s => s.Get(first, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Sitting(first, TimeSpan.FromHours(6)));
        _sessions.Setup(s => s.Get(second, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Sitting(second, TimeSpan.FromHours(5)));

        await Saga().Consume(ContextOf(new OverdueScoreBatchesFlushedEvent(Now)));

        _mediator.Verify(m => m.Send(It.Is<ReplaySessionCommand>(c => c.SessionId == first),
            It.IsAny<CancellationToken>()), Times.Once);
        _mediator.Verify(m => m.Send(It.Is<ReplaySessionCommand>(c => c.SessionId == second),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PLAYAPI-020")]
    public async Task TheSweepWaitsOutEachMixsOwnWindow()
    {
        // RISE keeps a quiet sitting open for 4 hours, the pad mixes for 15 minutes, and the sweep
        // gives each its own ask so the long window never crowds the short one out of the cap.
        _sessions.Setup(s => s.ListOverdueSittings(It.IsAny<IReadOnlyCollection<MixEnum>>(),
                It.IsAny<DateTimeOffset>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ScoreSessionRecord>());

        await Saga().Consume(ContextOf(new OverdueScoreBatchesFlushedEvent(Now)));

        _sessions.Verify(s => s.ListOverdueSittings(
            It.Is<IReadOnlyCollection<MixEnum>>(m =>
                m.Count == 2 && m.Contains(MixEnum.Rise) && m.Contains(MixEnum.RiseArcade)),
            Now - TimeSpan.FromHours(4) - TimeSpan.FromMinutes(5), 25, It.IsAny<CancellationToken>()), Times.Once);
        _sessions.Verify(s => s.ListOverdueSittings(
            It.Is<IReadOnlyCollection<MixEnum>>(m =>
                m.Count == 2 && m.Contains(MixEnum.Phoenix) && m.Contains(MixEnum.Phoenix2)),
            Now - TimeSpan.FromMinutes(20), 25, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PLAYAPI-016")]
    public async Task ARisePlayHoursAfterTheLastStillJoinsTheOpenSitting()
    {
        // Three hours away from the desk is still one evening on RISE (docs/design/rise.md D25), and
        // the sitting's close moves out to 4 hours past this arrival.
        var open = Guid.NewGuid();
        _sessions.Setup(s => s.GetOpenSittings(UserId, MixEnum.Rise, Now - TimeSpan.FromHours(4),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new OpenSitting(open, Now.AddHours(-4), Now.AddHours(-3).AddMinutes(-10)) });

        await Saga().Handle(Record(false, Play(Now.AddMinutes(-10))), CancellationToken.None);

        _sessions.Verify(s => s.Open(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<MixEnum>(), It.IsAny<string>(),
            It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _mediator.Verify(m => m.Send(It.Is<RecordObservedPlaysCommand>(c => c.SessionId == open),
            It.IsAny<CancellationToken>()), Times.Once);
        _scheduler.Verify(s => s.SchedulePublish(
            Now.UtcDateTime + TimeSpan.FromHours(4) + ScoreBatchPolicy.DrainBuffer,
            It.Is<SittingSaga.CloseSittingCommand>(c => c.SessionId == open), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PLAYAPI-017")]
    public async Task ARiseSittingQuietForAnHourIsNotClosedByItsTimer()
    {
        var id = Guid.NewGuid();
        _sessions.Setup(s => s.Get(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Sitting(id, TimeSpan.FromHours(1)));

        await Saga().Consume(ContextOf(new SittingSaga.CloseSittingCommand(UserId, MixEnum.Rise, id)));

        _mediator.Verify(m => m.Send(It.IsAny<ReplaySessionCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "PLAYAPI-016")]
    public async Task APhoenix2SittingKeepsItsFifteenMinutes()
    {
        // D25 is RISE's alone: on Phoenix 2 a play 25 minutes after the last starts a sitting of its
        // own, and that sitting closes 15 minutes after this arrival.
        var earlier = Guid.NewGuid();
        _sessions.Setup(s => s.GetOpenSittings(UserId, MixEnum.Phoenix2, Now - TimeSpan.FromMinutes(15),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new OpenSitting(earlier, Now.AddMinutes(-40), Now.AddMinutes(-26)) });

        await Saga().Handle(RecordOn(MixEnum.Phoenix2, Play(Now.AddMinutes(-1))), CancellationToken.None);

        _sessions.Verify(s => s.Open(It.IsAny<Guid>(), UserId, MixEnum.Phoenix2, Source, null, null, Now,
            It.IsAny<CancellationToken>()), Times.Once);
        _mediator.Verify(m => m.Send(It.Is<RecordObservedPlaysCommand>(c => c.SessionId == earlier),
            It.IsAny<CancellationToken>()), Times.Never);
        _scheduler.Verify(s => s.SchedulePublish(
            Now.UtcDateTime + TimeSpan.FromMinutes(15) + ScoreBatchPolicy.DrainBuffer,
            It.IsAny<SittingSaga.CloseSittingCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PLAYAPI-020")]
    public async Task TheSweepAsksAboutEveryPhoenixScoredMixAndNoOther()
    {
        _sessions.Setup(s => s.ListOverdueSittings(It.IsAny<IReadOnlyCollection<MixEnum>>(),
                It.IsAny<DateTimeOffset>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ScoreSessionRecord>());

        await Saga().Consume(ContextOf(new OverdueScoreBatchesFlushedEvent(Now)));

        var asked = _sessions.Invocations
            .Where(i => i.Method.Name == nameof(IScoreSessionRepository.ListOverdueSittings))
            .SelectMany(i => (IReadOnlyCollection<MixEnum>)i.Arguments[0])
            .ToArray();
        Assert.Equal(Enum.GetValues<MixEnum>().Where(m => !m.UsesLegacyScoring()).OrderBy(m => m),
            asked.OrderBy(m => m));
    }

    private void OpenOnRise(params (Guid Id, TimeSpan QuietFor, DateTimeOffset LastPlayed)[] sittings)
    {
        _sessions.Setup(s => s.GetOpenSittings(UserId, MixEnum.Rise, DateTimeOffset.MinValue,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(sittings.Select(s => new OpenSitting(s.Id, s.LastPlayed.AddHours(-1), s.LastPlayed))
                .ToArray());
        foreach (var (id, quietFor, lastPlayed) in sittings)
        {
            _sessions.Setup(s => s.Get(id, It.IsAny<CancellationToken>())).ReturnsAsync(Sitting(id, quietFor));
            _sessions.Setup(s => s.GetLastPlayedAt(UserId, id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(lastPlayed);
        }
    }

    [Fact]
    [Trait("Verifies", "PLAYAPI-018")]
    public async Task ClosingAnnouncesEveryOpenSittingOnTheMixWithoutWaitingOutItsWindow()
    {
        // The capture app says the session is over two minutes after its last play; neither sitting is
        // anywhere near its 4 quiet hours, and both are announced now (docs/design/rise.md D25).
        var live = Guid.NewGuid();
        var backlog = Guid.NewGuid();
        OpenOnRise((live, TimeSpan.FromMinutes(2), Now.AddMinutes(-3)),
            (backlog, TimeSpan.FromMinutes(1), Now.AddHours(-6)));

        await Saga().Handle(new CloseOpenSittingsCommand(UserId, MixEnum.Rise), CancellationToken.None);

        _mediator.Verify(m => m.Send(It.Is<ReplaySessionCommand>(c =>
                c.SessionId == live && c.UserId == UserId && c.Announce),
            It.IsAny<CancellationToken>()), Times.Once);
        _mediator.Verify(m => m.Send(It.Is<ReplaySessionCommand>(c => c.SessionId == backlog && c.Announce),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PLAYAPI-018")]
    public async Task ClosingWithNothingOpenIsNothingToDo()
    {
        await Saga().Handle(new CloseOpenSittingsCommand(UserId, MixEnum.Rise), CancellationToken.None);

        _mediator.Verify(m => m.Send(It.IsAny<ReplaySessionCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "PLAYAPI-019")]
    public async Task ClosingASittingWhoseLastPlayIsMoreThanADayOldRecordsWithoutACard()
    {
        // D23 holds on a close the tool asked for too: an offline backlog closes quietly.
        var backlog = Guid.NewGuid();
        OpenOnRise((backlog, TimeSpan.FromMinutes(1), Now.AddDays(-2)));

        await Saga().Handle(new CloseOpenSittingsCommand(UserId, MixEnum.Rise), CancellationToken.None);

        _mediator.Verify(m => m.Send(It.Is<ReplaySessionCommand>(c => c.SessionId == backlog && !c.Announce),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PLAYAPI-019")]
    public async Task ClosingNeverAnnouncesASittingThatAlreadyWas()
    {
        // The lookup and the close are one read apart; a sitting that was replayed or announced in
        // between is left alone rather than announced twice.
        var replayed = Guid.NewGuid();
        OpenOnRise((replayed, TimeSpan.FromMinutes(2), Now.AddMinutes(-3)));
        _sessions.Setup(s => s.Get(replayed, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Sitting(replayed, TimeSpan.FromMinutes(2), newCount: 2));

        await Saga().Handle(new CloseOpenSittingsCommand(UserId, MixEnum.Rise), CancellationToken.None);

        _mediator.Verify(m => m.Send(It.IsAny<ReplaySessionCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}

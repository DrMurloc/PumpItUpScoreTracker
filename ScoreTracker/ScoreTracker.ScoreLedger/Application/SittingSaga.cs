using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Contracts.Events;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class SittingSaga(
    IScoreSessionRepository sessions,
    IMediator mediator,
    IMessageScheduler scheduler,
    IDateTimeOffsetAccessor dateTime,
    SittingGate gate,
    IChartRepository charts,
    IBus bus,
    ILogger<SittingSaga> logger)
    : IRequestHandler<RecordSittingPlaysCommand>,
        IRequestHandler<CloseOpenSittingsCommand>,
        IConsumer<SittingSaga.CloseSittingCommand>,
        IConsumer<OverdueScoreBatchesFlushedEvent>
{
    private const int SweepCap = 25;

    private static readonly (TimeSpan OverdueAfter, MixEnum[] Mixes)[] SweepGroups = Enum.GetValues<MixEnum>()
        .Where(mix => !mix.UsesLegacyScoring())
        .GroupBy(ScoreBatchPolicy.SittingOverdueAfter)
        .Select(group => (group.Key, group.ToArray()))
        .ToArray();

    public sealed record CloseSittingCommand(Guid UserId, MixEnum Mix, Guid SessionId);

    public async Task Handle(RecordSittingPlaysCommand request, CancellationToken cancellationToken)
    {
        if (request.Plays.Count == 0) return;
        var now = dateTime.Now;
        var window = ScoreBatchPolicy.SittingQuietWindow(request.Mix);
        using var entered = await gate.Enter(request.UserId, request.Mix, cancellationToken);

        await NoteCountWatch.LearnBlankCounts(charts, request.Mix, request.Plays, cancellationToken);

        var open = await sessions.GetOpenSittings(request.UserId, request.Mix, now - window, cancellationToken);
        var plan = SittingPlanner.Plan(open, request.Plays.Select(p => p.PlayedAt).ToArray(), window);
        foreach (var opened in plan.Opened)
            await sessions.Open(opened.Id, request.UserId, request.Mix, request.Source, null, null, now,
                cancellationToken);

        foreach (var sitting in request.Plays.Select((play, i) => (Play: play, SittingId: plan.SittingIds[i]))
                     .GroupBy(x => x.SittingId, x => x.Play))
        {
            var plays = sitting.ToArray();
            foreach (var play in plays.Where(p => !p.IsBroken || request.RecordBrokenAsBest))
                await mediator.Send(new UpdatePhoenixBestAttemptCommand(play.ChartId, play.IsBroken, play.Score,
                    play.Plate, KeepBestStats: true, Source: request.Source, Mix: request.Mix,
                    SessionId: sitting.Key, RecordedAt: play.PlayedAt, Judgements: play.Judgements,
                    DeferAnnouncement: true), cancellationToken);
            await mediator.Send(new RecordObservedPlaysCommand(request.UserId, request.Mix, request.Source,
                sitting.Key, plays, IncludeBroken: request.RecordBrokenAsBest), cancellationToken);

            await sessions.TouchArrival(sitting.Key, now, cancellationToken);
            await scheduler.SchedulePublish(now.UtcDateTime + window + ScoreBatchPolicy.DrainBuffer,
                new CloseSittingCommand(request.UserId, request.Mix, sitting.Key), cancellationToken);
        }

        var judged = request.Plays
            .Where(p => p.Judgements != null && p.Score != null
                        && !BestAttemptPolicy.IsWalkOff(p.IsBroken, p.Score, p.Judgements))
            .Select(p => new JudgedPlaysRecordedEvent.JudgedPlay(p.ChartId, p.Score!.Value,
                BestAttemptPolicy.PlateFor(p.IsBroken, p.Plate), p.IsBroken, p.PlayedAt))
            .ToArray();
        if (judged.Length > 0)
            await bus.Publish(new JudgedPlaysRecordedEvent(request.UserId, request.Mix, judged),
                cancellationToken);
    }

    public async Task Handle(CloseOpenSittingsCommand request, CancellationToken cancellationToken)
    {
        using var entered = await gate.Enter(request.UserId, request.Mix, cancellationToken);
        var open = await sessions.GetOpenSittings(request.UserId, request.Mix, DateTimeOffset.MinValue,
            cancellationToken);
        foreach (var sitting in open)
            await CloseHeld(request.UserId, sitting.Id, waitOutQuietWindow: false, cancellationToken);
    }

    public async Task Consume(ConsumeContext<CloseSittingCommand> context)
    {
        var message = context.Message;
        await Close(message.UserId, message.Mix, message.SessionId, context.CancellationToken);
    }

    public async Task Consume(ConsumeContext<OverdueScoreBatchesFlushedEvent> context)
    {
        var now = dateTime.Now;
        foreach (var (overdueAfter, mixes) in SweepGroups)
        {
            var overdue = await sessions.ListOverdueSittings(mixes, now - overdueAfter, SweepCap,
                context.CancellationToken);
            foreach (var sitting in overdue)
                try
                {
                    await Close(sitting.UserId, sitting.Mix, sitting.Id, context.CancellationToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Closing overdue sitting {SessionId} failed", sitting.Id);
                }
        }
    }

    private async Task Close(Guid userId, MixEnum mix, Guid sessionId, CancellationToken cancellationToken)
    {
        using var entered = await gate.Enter(userId, mix, cancellationToken);
        await CloseHeld(userId, sessionId, waitOutQuietWindow: true, cancellationToken);
    }

    private async Task CloseHeld(Guid userId, Guid sessionId, bool waitOutQuietWindow,
        CancellationToken cancellationToken)
    {
        var sitting = await sessions.Get(sessionId, cancellationToken);
        if (sitting is null || sitting.ProcessedAt is not null) return;
        if (sitting.NewCount > 0 || sitting.UpscoreCount > 0) return;
        if (waitOutQuietWindow &&
            dateTime.Now - sitting.LastActivityAt < ScoreBatchPolicy.SittingQuietWindow(sitting.Mix)) return;
        var lastPlayed = await sessions.GetLastPlayedAt(userId, sessionId, cancellationToken);
        var announce = lastPlayed == null || dateTime.Now - lastPlayed.Value <= ScoreBatchPolicy.SittingCardCutoff;
        await mediator.Send(new ReplaySessionCommand(userId, sessionId, announce), cancellationToken);
    }
}

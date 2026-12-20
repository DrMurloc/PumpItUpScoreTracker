using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Contracts.Messages;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Contracts.Events;

namespace ScoreTracker.OfficialMirror.Application;

internal sealed class RecoverInterruptedImportsConsumer : IConsumer<RecoverInterruptedImportsCommand>,
    IConsumer<OverdueScoreBatchesFlushedEvent>
{
    private static readonly TimeSpan Lookback = TimeSpan.FromDays(1);

    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly ILogger<RecoverInterruptedImportsConsumer> _logger;
    private readonly IMediator _mediator;
    private readonly IImportResultRepository _results;

    public RecoverInterruptedImportsConsumer(IMediator mediator, IImportResultRepository results,
        IDateTimeOffsetAccessor dateTime, ILogger<RecoverInterruptedImportsConsumer> logger)
    {
        _mediator = mediator;
        _results = results;
        _dateTime = dateTime;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<RecoverInterruptedImportsCommand> context)
    {
        var bootedAt = context.Message.BootedAt;
        var token = context.CancellationToken;
        var now = _dateTime.Now;

        var abandoned = await _results.CloseAbandoned(bootedAt - Lookback, now, token);
        var runs = await _results.GetUnfinishedStartedBetween(bootedAt - Lookback, bootedAt, token);

        var replayed = 0;
        var closed = 0;
        var failed = 0;
        foreach (var run in runs)
            try
            {
                if (run.SessionId is { } sessionId &&
                    await _mediator.Send(new ReplaySessionCommand(run.UserId, sessionId), token) > 0)
                    replayed++;
                await _results.MarkInterrupted(run.Id, now, token);
                closed++;
            }
            catch (Exception e) when (!token.IsCancellationRequested)
            {
                failed++;
                _logger.LogError(e, "Startup recovery could not finish import run {RunId}", run.Id);
            }

        if ((replayed > 0 || closed > 0 || abandoned > 0 || failed > 0) && _logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation(
                "Startup recovery: replayed {Replayed} session(s), closed {Closed} run(s) that never reported back, closed {Abandoned} older than a day without notice, {Failed} failed",
                replayed, closed, abandoned, failed);
    }

    public async Task Consume(ConsumeContext<OverdueScoreBatchesFlushedEvent> context)
    {
        var token = context.CancellationToken;
        var runs = await _results.GetFailedSince(context.Message.FlushedAt - Lookback, token);

        var replayed = 0;
        foreach (var run in runs)
            try
            {
                if (await _mediator.Send(new ReplaySessionCommand(run.UserId, run.SessionId!.Value), token) > 0)
                    replayed++;
            }
            catch (Exception e) when (!token.IsCancellationRequested)
            {
                _logger.LogError(e, "Could not replay the session of failed import run {RunId}", run.Id);
            }

        if (replayed > 0 && _logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation("Replayed {Replayed} session(s) of import runs that failed after saving",
                replayed);
    }
}

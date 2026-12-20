using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Domain;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class SessionRecoverySaga :
    IRequestHandler<ReplaySessionCommand, int>,
    IConsumer<ScoreHighlightsCapturedEvent>
{
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly IScoreJournalRepository _journal;
    private readonly ILogger<SessionRecoverySaga> _logger;
    private readonly IPhoenixRecordRepository _records;
    private readonly IScoreSessionRepository _sessions;
    private readonly IBus _bus;

    public SessionRecoverySaga(IScoreSessionRepository sessions, IScoreJournalRepository journal,
        IPhoenixRecordRepository records, IBus bus, IDateTimeOffsetAccessor dateTime,
        ILogger<SessionRecoverySaga> logger)
    {
        _sessions = sessions;
        _journal = journal;
        _records = records;
        _bus = bus;
        _dateTime = dateTime;
        _logger = logger;
    }

    public async Task<int> Handle(ReplaySessionCommand request, CancellationToken cancellationToken)
    {
        var session = await _sessions.Get(request.SessionId, cancellationToken);
        if (session is null) return 0;
        if (session.ProcessedAt is not null) return 0;
        if (session.NewCount > 0 || session.UpscoreCount > 0) return 0;

        var entries = await _journal.GetSessionEntries(request.UserId, request.SessionId, cancellationToken);
        var chartIds = entries.Select(e => e.ChartId).Distinct().ToArray();
        if (chartIds.Length == 0)
        {
            await _sessions.MarkProcessed(request.SessionId, _dateTime.Now, cancellationToken);
            return 0;
        }

        var histories = await _journal.GetChartHistories(request.UserId, chartIds, cancellationToken);
        var replayed = SessionReplayBuilder.Build(session.Mix, entries, histories);
        if (replayed.Count == 0)
        {
            await _sessions.MarkProcessed(request.SessionId, _dateTime.Now, cancellationToken);
            return 0;
        }

        var batch = new PendingScoreBatch(session.Mix,
            replayed.Where(c => c.IsNewPass).Select(c => c.ChartId).ToArray(),
            replayed.Where(c => !c.IsNewPass).ToDictionary(c => c.ChartId, c => c.OldScore!.Value),
            request.SessionId);

        var involved = replayed.Select(c => c.ChartId).ToHashSet();
        var bests = (await _records.GetRecordedScores(session.Mix, request.UserId, cancellationToken) ?? [])
            .Where(r => involved.Contains(r.ChartId))
            .ToDictionary(r => r.ChartId);

        await _sessions.SetCounts(request.SessionId, _dateTime.Now, batch.NewChartIds.Length,
            batch.UpscoredChartIds.Count, cancellationToken);

        if (_logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation(
                "Replaying session {SessionId} for {UserId} on {Mix}: {New} new, {Upscored} upscored",
                request.SessionId, request.UserId, session.Mix, batch.NewChartIds.Length,
                batch.UpscoredChartIds.Count);

        await _bus.Publish(PlayerScoresUpdatedEvent.Create(_dateTime.Now, request.UserId, session.Mix,
            ScoreChangeAssembler.Build(batch, bests), request.SessionId, request.Announce), cancellationToken);

        return replayed.Count;
    }

    public async Task Consume(ConsumeContext<ScoreHighlightsCapturedEvent> context)
    {
        if (context.Message.SessionId is not { } sessionId) return;
        await _sessions.MarkProcessed(sessionId, _dateTime.Now, context.CancellationToken);
    }
}

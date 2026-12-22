using MassTransit;
using MediatR;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class UndoScoreSessionHandler(
        IScoreSessionRepository sessions,
        IScoreJournalRepository journal,
        IPhoenixRecordRepository records,
        ISeasonReader seasons,
        IDateTimeOffsetAccessor dateTime,
        IBus bus,
        IPlayerScoreBatchAccumulator batches)
    : IRequestHandler<UndoScoreSessionCommand, ScoreSessionUndoResult>
{
    public async Task<ScoreSessionUndoResult> Handle(UndoScoreSessionCommand request,
        CancellationToken cancellationToken)
    {
        var session = await sessions.Get(request.SessionId, cancellationToken);
        if (session == null || session.UserId != request.UserId)
            return new ScoreSessionUndoResult(ScoreSessionUndoOutcome.NotFound);
        if (!session.CanUndo) return new ScoreSessionUndoResult(ScoreSessionUndoOutcome.TooOld);

        var removed = await journal.GetSessionEntries(request.UserId, request.SessionId, cancellationToken);
        var chartIds = removed.Select(e => e.ChartId).Distinct().ToArray();

        await journal.DeleteSession(request.UserId, request.SessionId, cancellationToken);

        var restored = 0;
        var cleared = 0;
        var survivors = chartIds.Length == 0
            ? Array.Empty<ScoreJournalEntry>()
            : (await journal.GetChartHistories(request.UserId, chartIds, cancellationToken)).ToArray();
        foreach (var chartId in chartIds)
        {
            var best = SessionUndoReplay.BestOf(
                survivors.Where(e => e.ChartId == chartId && e.Mix == session.Mix));
            if (best == null)
            {
                await records.DeleteRecord(session.Mix, request.UserId, chartId, cancellationToken);
                cleared++;
                continue;
            }

            await records.UpdateBestAttempt(session.Mix, request.UserId,
                new RecordedPhoenixScore(chartId, best.Score, best.Plate, best.IsBroken, best.OccurredAt,
                    best.Source, best.Judgements), cancellationToken);
            restored++;
        }

        await ReplaySeasons(session.Mix, request.UserId, chartIds, survivors, cancellationToken);

        await sessions.Delete(request.SessionId, cancellationToken);
        batches.ForgetSession(request.UserId, session.Mix, request.SessionId, chartIds);
        await bus.Publish(new StoredScoresChangedEvent(request.UserId, session.Mix), cancellationToken);
        await bus.Publish(new ScoreSessionUndoneEvent(request.UserId, request.SessionId, session.Mix),
            cancellationToken);
        await bus.Publish(
            PlayerScoresUpdatedEvent.Create(dateTime.Now, request.UserId, session.Mix,
                Array.Empty<PlayerScoresUpdatedEvent.ScoreChange>()),
            cancellationToken);

        return new ScoreSessionUndoResult(ScoreSessionUndoOutcome.Undone, restored, cleared);
    }

    private async Task ReplaySeasons(MixEnum mix, Guid userId, IReadOnlyList<Guid> chartIds,
        IReadOnlyList<ScoreJournalEntry> survivors, CancellationToken cancellationToken)
    {
        if (chartIds.Count == 0 || !mix.HasSeasons()) return;
        if (await seasons.GetSeasonAt(dateTime.Now, cancellationToken) is not { IsSealed: false } season) return;

        foreach (var chartId in chartIds)
        {
            var best = SessionUndoReplay.BestOf(survivors.Where(e =>
                e.ChartId == chartId && e.Mix == mix && season.Holds(e.OccurredAt)
                && e.Source == ScoreJournalEntry.OfficialImportSource));
            if (best != null)
            {
                await records.UpdateBestAttempt(mix, userId,
                    new RecordedPhoenixScore(chartId, best.Score, best.Plate, best.IsBroken, best.OccurredAt,
                        best.Source, best.Judgements), season.Id, cancellationToken);
                continue;
            }

            var stored = await records.GetRecordedScore(mix, userId, chartId, season.Id, cancellationToken);
            if (stored != null && !season.Holds(stored.RecordedDate)) continue;
            await records.DeleteRecord(mix, userId, chartId, season.Id, cancellationToken);
        }
    }
}

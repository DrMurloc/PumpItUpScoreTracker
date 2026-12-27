using MediatR;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class GetScoreSessionUndoChangesHandler(IScoreSessionRepository sessions, IScoreJournalRepository journal,
        IPhoenixRecordRepository records)
    : IRequestHandler<GetScoreSessionUndoChangesQuery, IReadOnlyList<ScoreSessionUndoChange>?>
{
    public async Task<IReadOnlyList<ScoreSessionUndoChange>?> Handle(GetScoreSessionUndoChangesQuery request,
        CancellationToken cancellationToken)
    {
        var session = await sessions.Get(request.SessionId, cancellationToken);
        if (session == null || session.UserId != request.UserId || !session.CanUndo) return null;

        var goes = (await journal.GetSessionEntries(request.UserId, request.SessionId, cancellationToken))
            .ToLookup(play => play.ChartId);
        if (goes.Count == 0) return Array.Empty<ScoreSessionUndoChange>();

        var remains = (await journal.GetChartHistories(request.UserId, goes.Select(chart => chart.Key), cancellationToken))
            .Where(play => play.SessionId != request.SessionId && play.Mix == session.Mix)
            .ToLookup(play => play.ChartId);
        var today = (await records.GetRecordedScores(session.Mix, request.UserId, cancellationToken))
            .ToDictionary(record => record.ChartId);

        return goes.Select(chart => ChangeOf(chart.Key, today.GetValueOrDefault(chart.Key),
                SessionUndoReplay.BestOf(remains[chart.Key]),
                SessionUndoReplay.BestOf(chart.Where(play => play.IsBest))))
            .OfType<ScoreSessionUndoChange>().ToArray();
    }

    private static ScoreSessionUndoChange? ChangeOf(Guid chartId, RecordedPhoenixScore? now, ScoreJournalEntry? then,
        ScoreJournalEntry? given)
    {
        if (then == null)
            return now == null ? null : new ScoreSessionUndoChange(chartId, ScoreAfterUndo.GoesAway, now, null);

        if (now == null || now.Score != then.Score || now.Plate != then.Plate || now.IsBroken != then.IsBroken)
            return new ScoreSessionUndoChange(chartId, ScoreAfterUndo.GoesBack, now,
                new RecordedPhoenixScore(chartId, then.Score, then.Plate, then.IsBroken, then.OccurredAt, then.Source,
                    then.Judgements));

        return given != null && BestAttemptPolicy.Beats(given.Score, given.Plate, given.IsBroken, now.Score, now.Plate,
            now.IsBroken)
            ? new ScoreSessionUndoChange(chartId, ScoreAfterUndo.Stays, now, now)
            : null;
    }
}

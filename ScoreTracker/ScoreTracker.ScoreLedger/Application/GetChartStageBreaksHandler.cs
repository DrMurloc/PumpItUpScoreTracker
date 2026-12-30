using MediatR;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class GetChartStageBreaksHandler(
    IScoreJournalRepository journal,
    IMemoryCache cache)
    : IRequestHandler<GetChartStageBreaksQuery, ChartStageBreaksRecord>
{
    public async Task<ChartStageBreaksRecord> Handle(GetChartStageBreaksQuery request,
        CancellationToken cancellationToken)
    {
        var read = await cache.GetOrCreateAsync(
            LedgerCacheKeys.StageBreaks(request.Mix, request.ChartId),
            entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = LedgerCacheKeys.StageBreaksTtl;
                return journal.GetChartStageBreaks(request.Mix, request.ChartId, cancellationToken);
            });

        return new ChartStageBreaksRecord(
            (read?.Rows ?? Array.Empty<ChartStageBreakRow>())
            .Select(r => (Row: r, IsViewer: request.ViewerId != null && r.UserId == request.ViewerId))
            .Select(r => new ChartStageBreakRecord(r.Row.Judgements.NoteCount, r.Row.IsNonLifebarBreak, r.IsViewer,
                r.Row.PassPlate, r.Row.PassGrade, r.Row.Judgements.Misses, r.Row.IsWalkOff,
                r.IsViewer ? r.Row.OccurredAt : null))
            .ToArray(),
            read?.Unplaced ?? 0,
            read?.FinishedFails ?? 0);
    }
}

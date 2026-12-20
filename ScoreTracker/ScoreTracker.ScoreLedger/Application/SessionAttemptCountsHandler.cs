using MediatR;
using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class SessionAttemptCountsHandler(IScoreJournalRepository journal)
    : IRequestHandler<GetSessionAttemptCountsQuery, IReadOnlyDictionary<Guid, int>>
{
    public async Task<IReadOnlyDictionary<Guid, int>> Handle(GetSessionAttemptCountsQuery request,
        CancellationToken cancellationToken)
    {
        var wanted = request.ChartIds.ToHashSet();
        if (wanted.Count == 0) return new Dictionary<Guid, int>();

        var rows = await journal.GetSessionEntries(request.UserId, request.SessionId, cancellationToken);
        var counts = new Dictionary<Guid, int>();
        foreach (var chart in rows.Where(r => wanted.Contains(r.ChartId)).GroupBy(r => r.ChartId))
        {
            var ordered = chart.OrderBy(r => r.OccurredAt).ToArray();
            var clearedAt = Array.FindIndex(ordered, IsClear);
            if (clearedAt <= 0) continue;
            counts[chart.Key] = clearedAt;
        }

        return counts;
    }

    private static bool IsClear(ScoreJournalEntry entry)
    {
        return !entry.IsBroken && entry.Score != null;
    }
}

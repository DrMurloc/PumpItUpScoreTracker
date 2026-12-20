using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Domain;

internal static class SessionReplayBuilder
{
    internal sealed record ReplayedChange(Guid ChartId, bool IsNewPass, int? OldScore);

    public static IReadOnlyList<ReplayedChange> Build(MixEnum mix,
        IReadOnlyCollection<ScoreJournalEntry> sessionEntries,
        IReadOnlyCollection<ScoreJournalEntry> histories)
    {
        var written = sessionEntries
            .Where(e => e.IsBest && e.Mix == mix)
            .OrderBy(e => e.OccurredAt)
            .ToArray();
        if (written.Length == 0) return Array.Empty<ReplayedChange>();

        var byChart = histories
            .Where(h => h.Mix == mix && h.IsBest)
            .GroupBy(h => h.ChartId)
            .ToDictionary(g => g.Key, g => g.OrderBy(h => h.OccurredAt).ToArray());

        var changes = new List<ReplayedChange>();
        foreach (var chartId in written.Select(e => e.ChartId).Distinct())
        {
            var chartRows = written.Where(e => e.ChartId == chartId).ToArray();
            var first = chartRows[0];
            var last = chartRows[^1];
            var before = StateBefore(byChart, chartId, first);

            var wasBrokenOrAbsent = before?.IsBroken ?? true;
            if (wasBrokenOrAbsent && !last.IsBroken)
            {
                changes.Add(new ReplayedChange(chartId, IsNewPass: true, OldScore: null));
                continue;
            }

            var oldScore = before?.Score;
            var newScore = last.Score;
            if (oldScore != null && newScore != null && (int)oldScore.Value < (int)newScore.Value)
                changes.Add(new ReplayedChange(chartId, IsNewPass: false, OldScore: (int)oldScore.Value));
        }

        return changes;
    }

    private static ScoreJournalEntry? StateBefore(Dictionary<Guid, ScoreJournalEntry[]> byChart,
        Guid chartId, ScoreJournalEntry firstInSession)
    {
        if (!byChart.TryGetValue(chartId, out var rows)) return null;
        return rows.LastOrDefault(r => r.OccurredAt < firstInSession.OccurredAt);
    }
}

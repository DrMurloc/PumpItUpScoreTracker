using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ScoreLedger.Domain;

internal static class SeasonCountingPolicy
{
    public static SeasonId? SeasonFor(string source, DateTimeOffset observedAt, bool raisedExistingRecord,
        IReadOnlyList<SeasonRecord> seasons, DateTimeOffset now)
    {
        if (source != ScoreJournalEntry.OfficialImportSource) return null;

        var running = seasons.FirstOrDefault(s => s.Holds(now));
        if (running is not { IsSealed: false }) return null;

        return running.Holds(observedAt) || raisedExistingRecord ? running.Id : null;
    }
}

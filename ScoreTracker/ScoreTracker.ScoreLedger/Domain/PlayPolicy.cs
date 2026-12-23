using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ScoreLedger.Domain;

internal static class PlayPolicy
{
    public static readonly DateTimeOffset JudgmentsKeptSince = new(2026, 7, 17, 0, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset EveryPlayKeptSince = new(2026, 7, 30, 0, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset StageBreaksMarkedSince = new(2026, 8, 17, 0, 0, 0, TimeSpan.Zero);

    private const string SongListSource = ScoreJournalEntry.PlaysApiSourcePrefix + "watcher-songlist";

    public static StoredScores Classify(IEnumerable<RecordedPhoenixScore> records, IEnumerable<KeptRow> rows,
        IReadOnlyDictionary<Guid, Chart> charts, bool areRecordsPublic = false)
    {
        var plays = new List<ScoreJournalEntry>();
        var earlierJudgedPlays = new List<ScoreJournalEntry>();
        var passesOutsidePlays = new List<PassOutsidePlays>();
        var chartsWithAnOlderPass = new HashSet<Guid>();
        foreach (var row in rows.Where(r => charts.ContainsKey(r.Entry.ChartId))
                     .OrderBy(r => r.Entry.OccurredAt).ThenBy(r => r.Entry.ChartId))
        {
            var kept = row.Entry;
            if (row.HasOlderPass && chartsWithAnOlderPass.Add(kept.ChartId))
                passesOutsidePlays.Add(new PassOutsidePlays(kept.ChartId, row.BestOlderPass));

            var hasOwnTime = HasATimeOfItsOwn(kept, row.SessionStartedAt);
            if (hasOwnTime && kept.OccurredAt >= EveryPlayKeptSince)
            {
                plays.Add(kept with { IsStageBroken = IsStageBreak(kept, charts[kept.ChartId].NoteCount) });
                continue;
            }

            if (hasOwnTime && kept.Judgements != null) earlierJudgedPlays.Add(kept);
            if (!kept.IsBroken)
                passesOutsidePlays.Add(new PassOutsidePlays(kept.ChartId, kept.Score, kept.OccurredAt));
        }

        return new StoredScores(records.Where(r => charts.ContainsKey(r.ChartId)).ToArray(), plays,
            earlierJudgedPlays, passesOutsidePlays, areRecordsPublic);
    }

    private static bool HasATimeOfItsOwn(ScoreJournalEntry kept, DateTimeOffset? sessionStartedAt)
    {
        if (kept.Source.StartsWith(ScoreJournalEntry.PlaysApiSourcePrefix, StringComparison.Ordinal))
            return kept.Source != SongListSource;

        return kept.Source == ScoreJournalEntry.OfficialImportSource
               && (kept.Judgements != null || kept.IsStageBroken || kept.OccurredAt < sessionStartedAt);
    }

    private static bool IsStageBreak(ScoreJournalEntry kept, int? noteCount)
    {
        return kept.IsStageBroken
               || (kept.IsBroken && kept.OccurredAt < StageBreaksMarkedSince
                                 && kept.Judgements?.NoteCount < noteCount);
    }
}

internal sealed record KeptRow(ScoreJournalEntry Entry, DateTimeOffset? SessionStartedAt = null,
    bool HasOlderPass = false, PhoenixScore? BestOlderPass = null);

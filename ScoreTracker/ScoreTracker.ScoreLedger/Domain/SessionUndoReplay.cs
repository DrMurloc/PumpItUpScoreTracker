using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Contracts;

namespace ScoreTracker.ScoreLedger.Domain;

internal static class SessionUndoReplay
{
    public static ScoreJournalEntry? BestOf(IEnumerable<ScoreJournalEntry> surviving)
    {
        ScoreJournalEntry? best = null;
        foreach (var play in surviving.Where(p => BestAttemptPolicy.CanBeRecord(p.IsStageBroken))
                     .OrderBy(p => p.OccurredAt))
        {
            if (best == null || IsAuthoritative(play))
            {
                best = play;
                continue;
            }

            if (BestAttemptPolicy.Beats(best.Score, best.Plate, best.IsBroken,
                    play.Score, play.Plate, play.IsBroken))
                best = play;
        }

        return best;
    }

    private static bool IsAuthoritative(ScoreJournalEntry play)
    {
        return play.Source is ScoreJournalEntry.ManualSource or ScoreJournalEntry.CsvSource;
    }
}

using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Domain.Services;

public static class PlayMeasure
{
    public static int Arrows(JudgementCounts judgements)
    {
        return judgements.Perfects + judgements.Greats + judgements.Goods + judgements.Bads;
    }

    public static double SecondsPlayed(ScoreJournalEntry play, Chart chart)
    {
        var wholeSong = chart.Song.Duration.TotalSeconds;
        if (!play.IsStageBroken) return wholeSong;

        return play.Judgements != null && chart.NoteCount > 0
            ? wholeSong * Math.Min(1, (double)play.Judgements.NoteCount / chart.NoteCount.Value)
            : 0;
    }
}

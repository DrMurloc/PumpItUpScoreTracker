using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Domain;

internal static class TopGradeStreak
{
    private const int LowestLevel = 10;

    public static IReadOnlyList<ScoreJournalEntry> Longest(IEnumerable<ScoreJournalEntry> plays, MixFacts mix)
    {
        var topGrade = PhoenixLetterGradeHelperMethods.LadderFor(mix.Mix)[^1];
        var longest = new List<ScoreJournalEntry>();
        var running = new List<ScoreJournalEntry>();
        foreach (var play in plays.Where(p => TakesPart(p, mix)))
        {
            if (play.IsBroken || play.Score?.LetterGradeFor(mix.Mix) != topGrade)
            {
                running = new List<ScoreJournalEntry>();
                continue;
            }

            running.Add(play);
            if (running.Count >= longest.Count) longest = running;
        }

        return longest;
    }

    private static bool TakesPart(ScoreJournalEntry play, MixFacts mix)
    {
        if (play.Judgements == null && !play.IsStageBroken) return false;

        var chart = mix.ChartOf(play.ChartId);
        return chart.Type != ChartType.CoOp && chart.Level >= LowestLevel && !mix.IsOnItsLimboDay(play);
    }
}

using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class JudgedRuns
{
    private const int LowestLevelCompared = 10;
    private const int FewestFirstPassesOfAType = 9;
    private const int FewestNotesOfALostRun = 100;

    public static IEnumerable<RecapPlay> Of(PlayerOnMix player)
    {
        var seen = new HashSet<(Guid, int?, JudgementCounts?)>();
        return player.Plays.Where(play => play.HasJudgments
                                          && (play.Score == null || seen.Add((play.Chart.Id, play.Score, play.Judgements))));
    }

    public static IReadOnlyList<RecapPlay> HardFirstPassesOf(PlayerOnMix player)
    {
        return player.Plays.Where(play => !play.IsBroken).DistinctBy(pass => pass.Chart.Id)
            .Where(HasAJudgmentForEveryNote)
            .GroupBy(pass => pass.Chart.Type)
            .Where(type => type.Count() >= FewestFirstPassesOfAType)
            .SelectMany(type => HardestThirdOf(type.ToArray()))
            .ToArray();
    }

    public static IReadOnlyList<RecapPlay> LostRunsOf(PlayerOnMix player)
    {
        return Of(player).Where(run => run.IsALostRun && run.Chart.IsASingleOrDouble()
                && run.Chart.Level >= LowestLevelCompared && run.Judgements!.NoteCount >= FewestNotesOfALostRun)
            .ToArray();
    }

    public static IEnumerable<RecapPlay> FinishedOf(PlayerOnMix player)
    {
        return Of(player).Where(HasAJudgmentForEveryNote);
    }

    private static bool HasAJudgmentForEveryNote(RecapPlay run)
    {
        return run.Chart.IsASingleOrDouble() && run.Chart.Level >= LowestLevelCompared
            && run is { HasJudgments: true, Score: not null }
            && run.Judgements!.NoteCount == run.Chart.NoteCount;
    }

    private static IEnumerable<RecapPlay> HardestThirdOf(IReadOnlyCollection<RecapPlay> firstPasses)
    {
        var hardest = new List<RecapPlay>();
        foreach (var level in firstPasses.GroupBy(pass => (int)pass.Chart.Level).OrderByDescending(level => level.Key))
        {
            if (hardest.Count * 3 >= firstPasses.Count) break;
            hardest.AddRange(level);
        }

        return hardest;
    }
}

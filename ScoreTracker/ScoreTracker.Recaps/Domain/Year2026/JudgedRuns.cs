using ScoreTracker.SharedKernel.Enums;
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

internal readonly record struct JudgedRun(Guid ChartId, ChartType Type, int Level, bool IsCutShort, int Notes, int Greats, int Goods,
    int Bads, int Misses, int? Score)
{
    public static JudgedRun Of(RecapPlay run)
    {
        var judged = run.Judgements!;
        return new JudgedRun(run.Chart.Id, run.Chart.Type, run.Chart.Level, run.IsStageBroken, judged.NoteCount, judged.Greats,
            judged.Goods, judged.Bads, judged.Misses, run.Score);
    }
}

internal readonly record struct FinishedRun(int Level, int Notes, int Misses, int Bads, bool IsAPass)
{
    public static FinishedRun Of(RecapPlay run)
    {
        return new FinishedRun(run.Chart.Level, run.Judgements!.NoteCount, run.Judgements.Misses, run.Judgements.Bads, !run.IsBroken);
    }
}

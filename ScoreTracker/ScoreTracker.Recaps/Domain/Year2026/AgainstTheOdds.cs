namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class AgainstTheOdds
{
    private const int NotesFromHome = 10;
    private const int SlipsOfAFight = 8;
    private const int MissesOfAnUnlikelyPass = 5;
    private const int SimilarRunsCompared = 100;
    private const int PassesAmongThem = 10;
    private const int MostPassesCompared = 1_000;
    private const int OthersWhoTriedIt = 10;
    private const int OthersWhoFailedAWall = 3;

    public static Deed? AFewNotesFromTheEnd(PlayersYear year)
    {
        return year.Phoenix2.Plays
            .Where(play => play.IsStageBroken && play.IsALostRun && play.HasJudgments && play.Chart.IsASingleOrDouble()
                && play.Judgements!.Misses + play.Judgements.Bads >= SlipsOfAFight)
            .Select(play => (Play: play, NotesLeft: play.Chart.NoteCount - play.Judgements!.NoteCount))
            .Where(run => run.NotesLeft is > 0 and <= NotesFromHome)
            .OrderBy(run => run.NotesLeft)
            .Select(run => Deed.With(year, run.Play) with { Number = run.NotesLeft })
            .FirstOrDefault();
    }

    public static Deed? PassedWhatOthersFail(PlayersYear year, Others others)
    {
        return JudgedRuns.FinishedOf(year.Phoenix2)
            .Where(run => !run.IsBroken && run.Judgements!.Misses >= MissesOfAnUnlikelyPass)
            .OrderByDescending(pass => pass.Judgements!.Misses).Take(MostPassesCompared)
            .Select(pass => (Pass: pass,
                Similar: others.PassesAmongTheNearest(SimilarRunsCompared, pass)))
            .Where(pass => pass.Similar <= PassesAmongThem)
            .OrderBy(pass => pass.Similar).ThenByDescending(pass => (int)pass.Pass.Chart.Level).ThenBy(pass => pass.Pass.At)
            .Select(pass => Deed.With(year, pass.Pass) with { Number = pass.Pass.Judgements!.Misses })
            .FirstOrDefault();
    }

    public static Deed? PassedOnTheFirstTry(PlayersYear year, Others others)
    {
        return FirstTries.Of(year.Phoenix2).Where(first => !first.IsBroken)
            .Select(first => (Pass: first, Others: others.FirstTriesOn(first.Chart.Id)))
            .Where(first => first.Others.People >= OthersWhoTriedIt && first.Others.Passed * 3 <= first.Others.People)
            .OrderBy(first => first.Others.Passed / (double)first.Others.People)
            .ThenByDescending(first => (int)first.Pass.Chart.Level)
            .Select(first => Deed.With(year, first.Pass) with { Number = first.Others.Passed, Of = first.Others.People })
            .FirstOrDefault();
    }

    public static Deed? FirstToPassAWall(PlayersYear year, Others others)
    {
        return year.Phoenix2.Plays.Where(play => !play.IsBroken).DistinctBy(pass => pass.Chart.Id)
            .Where(pass => pass.HasJudgments && !others.HadPassed(pass.Chart.Id, pass.At))
            .Select(pass => (Pass: pass, OthersWhoHadFailed: others.HadFailed(pass.Chart.Id, pass.At)))
            .Where(wall => wall.OthersWhoHadFailed >= OthersWhoFailedAWall)
            .OrderByDescending(wall => wall.OthersWhoHadFailed)
            .Select(wall => Deed.With(year, wall.Pass) with { Number = wall.OthersWhoHadFailed })
            .FirstOrDefault();
    }
}

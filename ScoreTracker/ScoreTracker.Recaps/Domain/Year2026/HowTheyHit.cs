namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class HowTheyHit
{
    private const int HardFirstPassesToJudge = 10;
    private const int LostRunsToJudge = 10;
    private const int PlaysToJudge = 40;
    private const int FailsToJudge = 10;
    private const int FewestStops = 5;

    private const int Greats = 0;
    private const int Bads = 2;
    private const int Misses = 3;
    private const int Judgments = 4;
    private const int Score = 4;

    private static readonly DateTimeOffset FailsAreKeptSince = new(2026, 8, 20, 0, 0, 0, TimeSpan.Zero);

    public static Measure? BadsForEveryMiss(PlayersYear year)
    {
        if (SlipsOf(year) is not var (own, others)) return null;

        var bads = (own[Bads] + 1) / (others[Bads] + 1);
        var misses = (own[Misses] + 1) / (others[Misses] + 1);
        return new Measure(bads / misses, bads >= 1);
    }

    public static Measure? MoreMissesAmongTheSlips(PlayersYear year)
    {
        return MoreOfTheSlips(year, Misses);
    }

    public static Measure? MoreGreatsAmongTheSlips(PlayersYear year)
    {
        return MoreOfTheSlips(year, Greats);
    }

    public static Measure? PeopleNearbyBelow(PlayersYear year)
    {
        return PointsAboveOthers(year.Phoenix2, year.Person, year.Crowd.HardFirstPasses) is { } points
               && year.Crowd.PeopleNearbyBelow(year.Person, year.Player.Ratings?.CompetitiveLevel ?? 0, points) is { } below
            ? new Measure(below)
            : null;
    }

    public static Measure? FightInLostRuns(PlayersYear year)
    {
        var lost = JudgedRuns.LostRunsOf(year.Phoenix2);
        if (lost.Count < LostRunsToJudge) return null;

        var compared = lost
            .Select(run => FightOf(run)[0] - year.Crowd.LostRuns.AverageLike(run, year.Person)?[0])
            .OfType<double>().ToArray();
        return compared.Length == 0 ? null : new Measure(Math.Exp(compared.Average()));
    }

    public static Measure? PlaysFailed(PlayersYear year)
    {
        var plays = SinceFailsAreKept(year);
        var finished = plays.Count(play => !play.IsAStop);
        return plays.Count >= PlaysToJudge && finished > 0
            ? new Measure(plays.Count(play => play.IsAFail) / (double)finished)
            : null;
    }

    public static Measure? PlaysStopped(PlayersYear year)
    {
        var plays = SinceFailsAreKept(year);
        var stops = plays.Count(play => play.IsAStop);
        return plays.Count >= PlaysToJudge ? new Measure(stops / (double)plays.Count, stops >= FewestStops) : null;
    }

    public static Measure? FailsWalkedOff(PlayersYear year)
    {
        var fails = SinceFailsAreKept(year).Where(play => play.IsAFail).ToArray();
        return fails.Length >= FailsToJudge
            ? new Measure(fails.Count(fail => fail.IsWalkOff) / (double)fails.Length)
            : null;
    }

    public static double[] MarksOf(RecapPlay run)
    {
        var judged = run.Judgements!;
        double notes = judged.NoteCount;
        return new[]
        {
            judged.Greats / notes, judged.Goods / notes, judged.Bads / notes, judged.Misses / notes, run.Score!.Value
        };
    }

    public static double[] FightOf(RecapPlay lostRun)
    {
        var judged = lostRun.Judgements!;
        return new[] { Math.Log((judged.Goods + judged.Bads + 1) / (judged.Misses + 1.0)) };
    }

    public static double? PointsAboveOthers(PlayerOnMix player, Guid person, OtherPeoplesRuns others)
    {
        var compared = Compared(player, person, others);
        return compared is { Count: > 0 } ? compared.Average(run => run.Own[Score] - run.Others[Score]) : null;
    }

    private static Measure? MoreOfTheSlips(PlayersYear year, int judgment)
    {
        return SlipsOf(year) is var (own, others) && own.Sum() > 0
            ? new Measure(own[judgment] / own.Sum() - others[judgment] / others.Sum())
            : null;
    }

    private static (double[] Own, double[] Others)? SlipsOf(PlayersYear year)
    {
        if (Compared(year.Phoenix2, year.Person, year.Crowd.HardFirstPasses) is not { Count: > 0 } compared)
            return null;

        return (Enumerable.Range(0, Judgments).Select(i => compared.Sum(run => run.Own[i] * run.Notes)).ToArray(),
            Enumerable.Range(0, Judgments).Select(i => compared.Sum(run => run.Others[i] * run.Notes)).ToArray());
    }

    private static IReadOnlyList<(double[] Own, double[] Others, int Notes)>? Compared(PlayerOnMix player, Guid person,
        OtherPeoplesRuns others)
    {
        var hard = JudgedRuns.HardFirstPassesOf(player);
        if (hard.Count < HardFirstPassesToJudge) return null;

        return hard.Select(run => (Own: MarksOf(run), Others: others.AverageLike(run, person),
                Notes: run.Judgements!.NoteCount))
            .Where(run => run.Others != null).Select(run => (run.Own, run.Others!, run.Notes)).ToArray();
    }

    private static IReadOnlyList<RecapPlay> SinceFailsAreKept(PlayersYear year)
    {
        return JudgedRuns.Of(year.Phoenix2).Where(play => play.At >= FailsAreKeptSince).ToArray();
    }
}

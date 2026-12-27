using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class HowTheyHit
{
    private const int HardFirstPassesToJudge = 10;
    private const int LostRunsToJudge = 10;
    private const int PlaysToJudge = 40;
    private const int FewestStops = 5;

    private const int Greats = 0;
    private const int Bads = 2;
    private const int Misses = 3;
    private const int Judgments = 4;
    private const int Score = 4;

    private static readonly DateTimeOffset FailsAreKeptSince = new(2026, 8, 20, 0, 0, 0, TimeSpan.Zero);

    public static Measure? BadsForEveryMiss(OneOfTheCrowd who)
    {
        return TimesTheUsual(who) is var (bads, misses) ? new Measure(bads / misses, bads >= 1) : null;
    }

    public static (double Bads, double Misses)? TimesTheUsual(OneOfTheCrowd who)
    {
        return SlipsOf(who) is var (own, others)
            ? ((own[Bads] + 1) / (others[Bads] + 1), (own[Misses] + 1) / (others[Misses] + 1))
            : null;
    }

    public static Measure? MoreMissesAmongTheSlips(OneOfTheCrowd who)
    {
        return MoreThanOthers(MissesAmongTheSlips(who));
    }

    public static (double Own, double Others)? MissesAmongTheSlips(OneOfTheCrowd who)
    {
        return AmongTheSlips(who, Misses);
    }

    public static Measure? MoreGreatsAmongTheSlips(OneOfTheCrowd who)
    {
        return MoreThanOthers(GreatsAmongTheSlips(who));
    }

    public static (double Own, double Others)? GreatsAmongTheSlips(OneOfTheCrowd who)
    {
        return AmongTheSlips(who, Greats);
    }

    public static Measure? PeopleNearbyBelow(OneOfTheCrowd who)
    {
        return who.PeopleNearbyBelow is { } below ? new Measure(below) : null;
    }

    public static Measure? FightInLostRuns(OneOfTheCrowd who)
    {
        if (who.Year.LostRuns.Length < LostRunsToJudge) return null;

        var others = who.Crowd.LostRuns.AverageLeavingOut(who.Person);
        var compared = who.Year.LostRuns
            .Select(run => FightOf(run)[0] - others(run)?[0])
            .OfType<double>().ToArray();
        return compared.Length == 0 ? null : new Measure(Math.Exp(compared.Average()));
    }

    public static Measure? PlaysFailed(PlayersYear year)
    {
        return Stops(year).All >= PlaysToJudge ? Fails(year).From(1) : null;
    }

    public static Share Fails(PlayersYear year)
    {
        return Share.Of(SinceFailsAreKept(year).Where(play => !play.IsAStop).ToArray(), play => play.IsAFail);
    }

    public static Measure? PlaysStopped(PlayersYear year)
    {
        var stops = Stops(year);
        return stops.From(PlaysToJudge, stops.Part >= FewestStops);
    }

    public static Share Stops(PlayersYear year)
    {
        return Share.Of(SinceFailsAreKept(year), play => play.IsAStop);
    }

    public static PhoenixLetterGrade? TheGoalOfTheStops(PlayersYear year)
    {
        return SinceFailsAreKept(year).Where(play => play.IsAStop)
            .Select(stop => (Grade: stop.StoppedForGrade, Plate: stop.StoppedForGrade == null ? stop.StoppedForPlate : null))
            .Where(goal => goal.Grade != null || goal.Plate != null).GroupBy(goal => goal)
            .OrderByDescending(goal => goal.Count()).ThenByDescending(goal => goal.Key.Grade)
            .Select(goal => goal.Key.Grade).FirstOrDefault();
    }

    public static Share WalkOffs(PlayersYear year)
    {
        return Share.Of(SinceFailsAreKept(year).Where(play => play.IsAFail).ToArray(), fail => fail.IsWalkOff);
    }

    public static double[] MarksOf(JudgedRun run)
    {
        double notes = run.Notes;
        return new[] { run.Greats / notes, run.Goods / notes, run.Bads / notes, run.Misses / notes, run.Score!.Value };
    }

    public static double[] FightOf(JudgedRun lostRun)
    {
        return new[] { Math.Log((lostRun.Goods + lostRun.Bads + 1) / (lostRun.Misses + 1.0)) };
    }

    public static double? PointsAboveOthers(OneOfTheCrowd who)
    {
        return who.HardFirstPasses.Count == 0 ? null : who.HardFirstPasses.Average(run => run.Own[Score] - run.Others[Score]);
    }

    public static IReadOnlyList<ComparedPass> ComparedWithOthers(OneOfTheCrowd who)
    {
        if (who.Year.HardFirstPasses.Length < HardFirstPassesToJudge) return [];

        var others = who.Crowd.HardFirstPasses.AverageLeavingOut(who.Person);
        return who.Year.HardFirstPasses.Select(run => (Own: MarksOf(run), Others: others(run), run.Notes))
            .Where(run => run.Others != null).Select(run => new ComparedPass(run.Own, run.Others!, run.Notes)).ToArray();
    }

    private static Measure? MoreThanOthers((double Own, double Others)? share)
    {
        return share is var (own, others) ? new Measure(own - others) : null;
    }

    private static (double Own, double Others)? AmongTheSlips(OneOfTheCrowd who, int judgment)
    {
        return SlipsOf(who) is var (own, others) && own.Sum() > 0
            ? (own[judgment] / own.Sum(), others[judgment] / others.Sum())
            : null;
    }

    private static (double[] Own, double[] Others)? SlipsOf(OneOfTheCrowd who)
    {
        if (who.HardFirstPasses.Count == 0) return null;

        return (Enumerable.Range(0, Judgments).Select(i => who.HardFirstPasses.Sum(run => run.Own[i] * run.Notes)).ToArray(),
            Enumerable.Range(0, Judgments).Select(i => who.HardFirstPasses.Sum(run => run.Others[i] * run.Notes)).ToArray());
    }

    private static IReadOnlyList<RecapPlay> SinceFailsAreKept(PlayersYear year)
    {
        return JudgedRuns.Of(year.Phoenix2).Where(play => play.At >= FailsAreKeptSince).ToArray();
    }
}

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class WhatTheyPlayNext
{
    private const int LostRunsToJudge = 10;
    private const int PassesToJudge = 30;
    private const int PlaysToJudge = 50;
    private const int ChartsToJudge = 15;
    private const int LastSessionsLeftOut = 3;

    public static Measure? SameChartAfterALostRun(PlayersYear year)
    {
        return SameChartNext(year, play => play.IsALostRun, LostRunsToJudge);
    }

    public static Measure? SameChartAfterAPass(PlayersYear year)
    {
        return SameChartNext(year, play => !play.IsBroken, PassesToJudge);
    }

    public static Measure? ChartsPassedInAnEarlierSession(PlayersYear year)
    {
        var passedIn = new Dictionary<Guid, int>();
        for (var i = 0; i < year.Phoenix2.Sessions.Count; i++)
            foreach (var pass in year.Phoenix2.Sessions[i].Where(play => !play.IsBroken))
                passedIn.TryAdd(pass.Chart.Id, i);

        return ShareOfWholeSessions(year,
            (play, session) => passedIn.TryGetValue(play.Chart.Id, out var passed) && passed < session);
    }

    public static Measure? FirstTries(PlayersYear year)
    {
        var firstTries = year.Phoenix2.Plays.DistinctBy(play => play.Chart.Id)
            .ToHashSet<RecapPlay>(ReferenceEqualityComparer.Instance);
        return ShareOfWholeSessions(year, (play, _) => firstTries.Contains(play));
    }

    public static Measure? GoingBackToChartsThatWon(PlayersYear year)
    {
        var sessions = year.Phoenix2.Sessions;
        var passed = new HashSet<Guid>();
        var beatenIn = new Dictionary<Guid, int>();
        var lastPlayedIn = new Dictionary<Guid, int>();
        for (var i = 0; i < sessions.Count; i++)
            foreach (var chart in sessions[i].Where(play => play.Chart.IsASingleOrDouble()).GroupBy(play => play.Chart.Id))
            {
                lastPlayedIn[chart.Key] = i;
                if (chart.Any(play => !play.IsBroken)) passed.Add(chart.Key);
                else if (!passed.Contains(chart.Key)) beatenIn.TryAdd(chart.Key, i);
            }

        var beaten = beatenIn.Where(chart => chart.Value < sessions.Count - LastSessionsLeftOut).ToArray();
        return year.HasFiftyPlays && beaten.Length >= ChartsToJudge
            ? new Measure(beaten.Count(chart => lastPlayedIn[chart.Key] > chart.Value) / (double)beaten.Length)
            : null;
    }

    private static Measure? SameChartNext(PlayersYear year, Func<RecapPlay, bool> after, int least)
    {
        var next = WholeSessionsOf(year)
            .SelectMany(session => session.Plays.Zip(session.Plays.Skip(1)))
            .Where(plays => after(plays.First))
            .Select(plays => plays.First.Chart.Id == plays.Second.Chart.Id).ToArray();
        return year.HasFiftyPlays && next.Length >= least
            ? new Measure(next.Count(isTheSame => isTheSame) / (double)next.Length)
            : null;
    }

    private static Measure? ShareOfWholeSessions(PlayersYear year, Func<RecapPlay, int, bool> counts)
    {
        var plays = WholeSessionsOf(year)
            .SelectMany(session => session.Plays.Select(play => counts(play, session.Index))).ToArray();
        return plays.Length >= PlaysToJudge ? new Measure(plays.Count(play => play) / (double)plays.Length) : null;
    }

    private static IEnumerable<(IReadOnlyList<RecapPlay> Plays, int Index)> WholeSessionsOf(PlayersYear year)
    {
        return year.Phoenix2.Sessions.Select((plays, i) => (plays, i)).Where(session => year.IsWhole(session.i));
    }
}

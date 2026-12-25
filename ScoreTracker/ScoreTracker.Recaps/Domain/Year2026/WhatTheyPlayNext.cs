using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class WhatTheyPlayNext
{
    private const int LastSessionsLeftOut = 3;

    public static Share SameChartAfterALostRun(PlayersYear year)
    {
        return SameChartNext(year, play => play.IsALostRun);
    }

    public static Share SameChartAfterAPass(PlayersYear year)
    {
        return SameChartNext(year, play => !play.IsBroken);
    }

    public static Share ChartsPassedInAnEarlierSession(PlayersYear year)
    {
        var passedIn = new Dictionary<Guid, int>();
        for (var i = 0; i < year.Phoenix2.Sessions.Count; i++)
            foreach (var pass in year.Phoenix2.Sessions[i].Where(play => !play.IsBroken))
                passedIn.TryAdd(pass.Chart.Id, i);

        return ShareOfWholeSessions(year,
            (play, session) => passedIn.TryGetValue(play.Chart.Id, out var passed) && passed < session);
    }

    public static Share FirstTries(PlayersYear year)
    {
        var firstTries = year.Phoenix2.Plays.DistinctBy(play => play.Chart.Id)
            .ToHashSet<RecapPlay>(ReferenceEqualityComparer.Instance);
        return ShareOfWholeSessions(year, (play, _) => firstTries.Contains(play));
    }

    public static Share ChartsNewOnBothGames(PlayersYear year)
    {
        var onPhoenix = year.Player.Scores.Mixes.GetValueOrDefault(MixEnum.Phoenix);
        return new Share(year.Phoenix2.Plays.Select(play => play.Chart).DistinctBy(chart => chart.Id)
            .Count(chart => onPhoenix?.HasPassed(chart) != true), year.Phoenix2.Plays.Count);
    }

    public static Share GoingBackToChartsThatWon(PlayersYear year)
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

        return Share.Of(beatenIn.Where(chart => chart.Value < sessions.Count - LastSessionsLeftOut).ToArray(),
            chart => lastPlayedIn[chart.Key] > chart.Value);
    }

    private static Share SameChartNext(PlayersYear year, Func<RecapPlay, bool> after)
    {
        return Share.Of(WholeSessionsOf(year)
            .SelectMany(session => session.Plays.Zip(session.Plays.Skip(1)))
            .Where(plays => after(plays.First)).ToArray(), plays => plays.First.Chart.Id == plays.Second.Chart.Id);
    }

    private static Share ShareOfWholeSessions(PlayersYear year, Func<RecapPlay, int, bool> counts)
    {
        return Share.Of(WholeSessionsOf(year)
            .SelectMany(session => session.Plays.Select(play => counts(play, session.Index))).ToArray(), isOne => isOne);
    }

    private static IEnumerable<(IReadOnlyList<RecapPlay> Plays, int Index)> WholeSessionsOf(PlayersYear year)
    {
        return year.Phoenix2.Sessions.Select((plays, i) => (plays, i)).Where(session => year.IsWhole(session.i));
    }
}

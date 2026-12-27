namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class ComingBack
{
    public const int FailsOfRoundEleven = 10;

    private const double DaysOfALongWait = 30;
    private const int TriesOfALongWay = 5;

    public static Deed? PassedAfterFails(PlayersYear year, int leastFails)
    {
        return FirstPassesOf(year.Phoenix2).Where(first => first.FailsBefore >= leastFails)
            .OrderByDescending(first => first.FailsBefore).ThenByDescending(first => (int)first.Pass.Chart.Level)
            .Select(first => Deed.With(year, first.Pass) with { Number = first.FailsBefore })
            .FirstOrDefault();
    }

    public static Deed? PassedAMonthLater(PlayersYear year)
    {
        return FirstPassesOf(year.Phoenix2)
            .Where(first => first.Pass.HasJudgments && first.FailedFirstAt != null)
            .Select(first => (first.Pass, Wait: (first.Pass.At - first.FailedFirstAt!.Value).TotalDays))
            .Where(first => Math.Round(first.Wait, 1) >= DaysOfALongWait)
            .OrderByDescending(first => first.Wait).ThenByDescending(first => (int)first.Pass.Chart.Level)
            .Select(first => Deed.With(year, first.Pass) with { Number = (int)first.Wait })
            .FirstOrDefault();
    }

    public static Deed? PassedWithTheLastSong(PlayersYear year)
    {
        return LastSongsPassedForTheFirstTime(year.Phoenix2).Where(last => last.FailsThatSession > 0)
            .OrderByDescending(last => last.FailsThatSession)
            .Select(last => Deed.With(year, last.Pass) with { Number = last.FailsThatSession })
            .FirstOrDefault();
    }

    public static Deed? PerfectAfterManyTries(PlayersYear year)
    {
        return FirstPerfectGamesOf(year.Phoenix2).Where(perfect => perfect.Tries >= TriesOfALongWay)
            .OrderByDescending(perfect => perfect.Tries)
            .Select(perfect => Deed.With(year, perfect.Play) with { Number = perfect.Tries })
            .FirstOrDefault();
    }

    private static IEnumerable<(RecapPlay Pass, int FailsBefore, DateTimeOffset? FailedFirstAt)> FirstPassesOf(
        PlayerOnMix player)
    {
        var fails = new Dictionary<Guid, (int Count, DateTimeOffset? FirstAt)>();
        var passed = new HashSet<Guid>();
        foreach (var play in player.Plays)
        {
            var before = fails.GetValueOrDefault(play.Chart.Id);
            if (play.IsAFail)
                fails[play.Chart.Id] = (before.Count + 1, before.FirstAt ?? (play.HasADate ? play.At : null));
            else if (!play.IsBroken && passed.Add(play.Chart.Id))
                yield return (play, before.Count, before.FirstAt);
        }
    }

    private static IEnumerable<(RecapPlay Pass, int FailsThatSession)> LastSongsPassedForTheFirstTime(
        PlayerOnMix player)
    {
        var passed = new HashSet<Guid>();
        foreach (var session in player.Sessions)
        {
            var last = session[^1];
            foreach (var pass in session.SkipLast(1).Where(play => !play.IsBroken)) passed.Add(pass.Chart.Id);
            if (last.IsBroken || !passed.Add(last.Chart.Id) || !last.HasJudgments) continue;

            yield return (last, session.Count(play => play.IsAFail && play.Chart.Id == last.Chart.Id));
        }
    }

    private static IEnumerable<(RecapPlay Play, int Tries)> FirstPerfectGamesOf(PlayerOnMix player)
    {
        var tries = new Dictionary<Guid, int>();
        var perfect = new HashSet<Guid>();
        foreach (var play in player.Plays)
        {
            var count = tries[play.Chart.Id] = tries.GetValueOrDefault(play.Chart.Id) + 1;
            if (play.IsAPerfectGame && perfect.Add(play.Chart.Id)) yield return (play, count);
        }
    }
}

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class OneSession
{
    private const int ChartsOfNewShoes = 5;
    private const int SongsOfAStairway = 6;

    public static Deed? EveryOldScoreBeaten(PlayersYear year)
    {
        return RematchesOf(year.Phoenix2)
            .Where(session => session.Beaten == session.Replayed && session.Replayed >= ChartsOfNewShoes)
            .OrderByDescending(session => session.Replayed)
            .Select(session => new Deed
            {
                Day = DateOnly.FromDateTime(session.From.UtcDateTime), Number = session.Replayed
            })
            .FirstOrDefault();
    }

    public static Deed? OneLevelHigherEachSong(PlayersYear year)
    {
        return year.Phoenix2.Sessions.SelectMany(ClimbsOf).Where(climb => climb.Songs >= SongsOfAStairway)
            .OrderByDescending(climb => climb.Songs)
            .Select(climb => Deed.With(climb.From) with { Number = climb.Songs })
            .FirstOrDefault();
    }

    private static IEnumerable<(DateTimeOffset From, int Replayed, int Beaten)> RematchesOf(PlayerOnMix player)
    {
        var best = new Dictionary<Guid, int>();
        foreach (var session in player.Sessions)
        {
            var replayed = session.GroupBy(play => play.Chart.Id)
                .Where(plays => best.TryGetValue(plays.Key, out var old) && old < RecapPlay.PerfectScore).ToArray();
            yield return (session[0].At, replayed.Length, replayed.Count(plays =>
                plays.Any(play => !play.IsBroken && play.HasJudgments && play.Score > best[plays.Key])));

            foreach (var pass in session.Where(play => !play.IsBroken && play.Score != null))
                best[pass.Chart.Id] = Math.Max(best.GetValueOrDefault(pass.Chart.Id), pass.Score!.Value);
        }
    }

    private static IEnumerable<(RecapPlay From, int Songs)> ClimbsOf(IReadOnlyList<RecapPlay> session)
    {
        var from = 0;
        for (var i = 1; i <= session.Count; i++)
        {
            if (i < session.Count && IsOneLevelHigher(session[i - 1], session[i])) continue;

            yield return (session[from], i - from);
            from = i;
        }
    }

    private static bool IsOneLevelHigher(RecapPlay play, RecapPlay next)
    {
        return play.Chart.IsASingleOrDouble() && next.Chart.IsASingleOrDouble()
            && (int)next.Chart.Level - play.Chart.Level == 1;
    }
}

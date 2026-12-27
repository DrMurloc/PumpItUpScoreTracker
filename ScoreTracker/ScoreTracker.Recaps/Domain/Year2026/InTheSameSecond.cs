namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class InTheSameSecond
{
    public static Deed? TheSameScore(PlayersYear year)
    {
        return Beside(year, play => play.Score < RecapPlay.PerfectScore, (play, other) => other.Score == play.Score)
            .Select(play => Deed.With(year, play) with { Score = play.Score })
            .FirstOrDefault();
    }

    public static Deed? APerfectGameEach(PlayersYear year)
    {
        return Beside(year, play => play is { IsAPerfectGame: true, HasJudgments: true },
                (_, other) => other.IsAJudgedPerfectGame)
            .Select(play => Deed.With(year, play))
            .FirstOrDefault();
    }

    private static IEnumerable<RecapPlay> Beside(PlayersYear year, Func<RecapPlay, bool> counts,
        Func<RecapPlay, Finish, bool> goesWith)
    {
        return year.Phoenix2.DatedPlays.Where(counts)
            .Where(play => year.Crowd.Together.OthersAtTheSameMoment(year.Person, play)
                .Any(other => other.Finish.ChartId == play.Chart.Id && goesWith(play, other.Finish)))
            .OrderByDescending(play => (int)play.Chart.Level);
    }
}

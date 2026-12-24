namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class WhenTheyPlay
{
    private const int DaysInAWeek = 7;
    private const int ShortestWait = 3;
    private const int LongestWait = 14;
    private const int SessionsToJudge = 10;
    private const int SongsOfAWarmUp = 5;
    private const int WarmUpsToJudge = 6;
    private const int SongsOfAnOpening = 4;
    private const int OpeningsToJudge = 8;
    private const int FewestOpeningsOfOneSong = 3;

    private static readonly TimeSpan LongestBreak = TimeSpan.FromHours(2);
    private static readonly TimeSpan TheFirstSong = TimeSpan.FromMinutes(2);

    public static Measure? DaysPlayed(PlayersYear year)
    {
        var days = OwnDays.Of(year.Player);
        return days is { Played.Count: >= 8, All: >= 28 } ? new Measure(days.Played.Count / (double)days.All) : null;
    }

    public static Measure? DaysOnTwoWeekdays(PlayersYear year)
    {
        var days = OwnDays.Of(year.Player);
        return days is { Played.Count: >= 10, All: >= 42 }
            ? new Measure(SetWeekdays.ShareOfTheTwoMostCommon(days.Played), SetWeekdays.Are(days.Played))
            : null;
    }

    public static Measure? DaysAWeek(PlayersYear year)
    {
        var days = OwnDays.Of(year.Player);
        if (days is not { Played.Count: >= 5, All: >= 56 }) return null;

        var waits = days.Played.Zip(days.Played.Skip(1), (day, next) => next.DayNumber - day.DayNumber).ToArray();
        return new Measure(days.Played.Count * DaysInAWeek / (double)days.All,
            waits.Min() <= ShortestWait && waits.Max() >= LongestWait && !SetWeekdays.Are(days.Played));
    }

    public static Measure? MinutesOfASession(PlayersYear year)
    {
        var sessions = year.Phoenix2.Sessions;
        return sessions.Count >= SessionsToJudge ? new Measure(Middle.Of(sessions.Select(MinutesOf))) : null;
    }

    public static Measure? LevelsBelowTheMiddle(PlayersYear year)
    {
        var sessions = year.Phoenix2.Sessions.Where(session => session.Count >= SongsOfAWarmUp).ToArray();
        return year.HasFiftyPlays && sessions.Length >= WarmUpsToJudge
            ? new Measure(sessions.Average(session =>
                Middle.Of(session.Select(play => (double)play.Chart.Level)) - session[0].Chart.Level))
            : null;
    }

    public static Measure? SessionsTheSameSongOpens(PlayersYear year)
    {
        var openings = year.Phoenix2.Sessions
            .Where((session, i) => session.Count >= SongsOfAnOpening && year.IsWhole(i))
            .Select(session => session[0].Chart.Song.WithoutItsCut()).ToArray();
        if (openings.Length < OpeningsToJudge) return null;

        var most = openings.GroupBy(song => song).Max(song => song.Count());
        return new Measure(most / (double)openings.Length, most >= FewestOpeningsOfOneSong);
    }

    private static double MinutesOf(IReadOnlyList<RecapPlay> session)
    {
        return session.Zip(session.Skip(1), (play, next) => next.At - play.At).Where(wait => wait <= LongestBreak)
            .Aggregate(TheFirstSong, (minutes, wait) => minutes + wait).TotalMinutes;
    }
}

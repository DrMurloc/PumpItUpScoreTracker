namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class TimeSpent
{
    private static readonly TimeSpan TheLastSong = TimeSpan.FromSeconds(150);

    public static TimeSpan In(IReadOnlyList<RecapPlay> session)
    {
        return session[^1].At - session[0].At + TheLastSong;
    }

    public static TimeSpan In(IEnumerable<IReadOnlyList<RecapPlay>> sessions)
    {
        return Sum(sessions.Select(In));
    }

    public static TimeSpan WithASongOn(IEnumerable<RecapPlay> plays)
    {
        return Sum(plays.Select(play => play.TimeWithTheSongOn));
    }

    private static TimeSpan Sum(IEnumerable<TimeSpan> times)
    {
        return new TimeSpan(times.Sum(time => time.Ticks));
    }
}

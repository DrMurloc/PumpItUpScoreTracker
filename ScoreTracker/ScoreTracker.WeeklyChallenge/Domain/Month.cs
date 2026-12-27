namespace ScoreTracker.WeeklyChallenge.Domain;

internal sealed record Month(IReadOnlyList<DateTimeOffset> FinishedWeeks, bool IsRunning)
{
    private const int CountedForEachWeek = 4;

    private static readonly TimeSpan AWeek = TimeSpan.FromDays(7);

    public int Weeks => FinishedWeeks.Count + (IsRunning ? 1 : 0);

    public int Counts => CountedForEachWeek * Weeks;

    public static Month Of(DateTimeOffset? weekThatFinishedOn, IEnumerable<DateTimeOffset> finishedWeeks, DateTimeOffset now)
    {
        var day = weekThatFinishedOn - AWeek ?? now;
        return new Month(finishedWeeks.Where(finishedOn => AreInOneMonth(finishedOn - AWeek, day)).ToArray(), AreInOneMonth(day, now));
    }

    private static bool AreInOneMonth(DateTimeOffset one, DateTimeOffset other)
    {
        return (one.Year, one.Month) == (other.Year, other.Month);
    }
}

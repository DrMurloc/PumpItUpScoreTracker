namespace ScoreTracker.Leaderboards.Domain;

internal static class PlayDay
{
    private static readonly TimeSpan StartsAt = TimeSpan.FromHours(5);

    public static DateOnly Of(DateTimeOffset at)
    {
        return DateOnly.FromDateTime(at.UtcDateTime - StartsAt);
    }
}

namespace ScoreTracker.Domain.Services;

public static class PlayWeek
{
    public static DateOnly Of(DateOnly day)
    {
        return day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
    }

    public static DateOnly OfTheBoardThatEnds(DateTimeOffset at)
    {
        return Of(DateOnly.FromDateTime(at.UtcDateTime)).AddDays(-7);
    }
}

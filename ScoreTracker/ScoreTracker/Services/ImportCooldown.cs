namespace ScoreTracker.Web.Services;

public static class ImportCooldown
{
    public static int MinutesLeft(TimeSpan? retryAfter)
    {
        return Math.Max(1, (int)Math.Ceiling((retryAfter ?? TimeSpan.Zero).TotalMinutes));
    }
}

namespace ScoreTracker.Web.Services;

public static class MoMText
{
    public const string SeasonRoute = "/MarchOfMurlocs";
    public const string PlannerRoute = "/MarchOfMurlocs/Planner";

    public const string RulesRoute = "/MarchOfMurlocs/Rules";
    public static string SeasonPath(Guid seasonId) => $"{SeasonRoute}/{seasonId}";
    public static string SessionPath(Guid sessionId) => $"{SeasonRoute}/Session/{sessionId}";

    public static string SessionDownloadPath(Guid sessionId) => $"{SessionPath(sessionId)}?download=1";

    public static string RecordPath(Guid boardId) => $"{SeasonRoute}/Record/{boardId}";

    public static string EditPath(Guid sessionId) => $"{SeasonRoute}/Session/{sessionId}/Edit";

    public static string MinutesSeconds(TimeSpan time)
    {
        return $"{(int)time.TotalMinutes}:{time.Seconds:00}";
    }

    public static string HoursMinutesSeconds(TimeSpan time)
    {
        return $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}";
    }

    public static string DateSpan(DateTimeOffset start, DateTimeOffset end)
    {
        return start.Year == end.Year
            ? $"{start:d MMM} – {end:d MMM yyyy}"
            : $"{start:d MMM yyyy} – {end:d MMM yyyy}";
    }
}

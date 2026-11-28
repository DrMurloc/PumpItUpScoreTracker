using Microsoft.Extensions.Localization;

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

    public static string Ordinal(int place, IStringLocalizer<App> localizer)
    {
        return localizer[OrdinalKey(place), place];
    }

    public static string OrdinalSuffix(int place)
    {
        return OrdinalKey(place)[3..];
    }

    private static string OrdinalKey(int place)
    {
        var tens = place % 100;
        if (tens is >= 11 and <= 13) return "{0}th";
        return (place % 10) switch
        {
            1 => "{0}st",
            2 => "{0}nd",
            3 => "{0}rd",
            _ => "{0}th"
        };
    }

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

using Microsoft.Extensions.Localization;

namespace ScoreTracker.Web.Services;

public static class DailyStepReset
{
    public static string? In(DateTimeOffset expiration, DateTimeOffset now, IStringLocalizer<App> l)
    {
        var left = expiration - now;
        if (left <= TimeSpan.Zero) return null;
        if (left.TotalDays >= 1) return l["{0}d {1}h", (int)left.TotalDays, left.Hours];
        if (left.TotalHours >= 1) return l["{0}h {1}m", (int)left.TotalHours, left.Minutes];
        return l["{0}m", Math.Max(1, left.Minutes)];
    }
}

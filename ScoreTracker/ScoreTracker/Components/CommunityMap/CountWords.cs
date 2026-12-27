using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.CommunityMap;

public static class CountWords
{
    private const int DaysInAWeek = 7;

    public static string Members(this IStringLocalizer<App> l, int count)
    {
        return count == 1 ? l["{0} member", count] : l["{0} members", count.ToString("N0")];
    }

    public static string Guests(this IStringLocalizer<App> l, int count)
    {
        return count == 1 ? l["{0} guest", count] : l["{0} guests", count.ToString("N0")];
    }

    public static string Players(this IStringLocalizer<App> l, int count)
    {
        return count == 1 ? l["Communities: {0} player", count] : l["Leaderboards: {0} players", count.ToString("N0")];
    }

    public static string Countries(this IStringLocalizer<App> l, int count)
    {
        return count == 1 ? l["{0} country", count] : l["{0} countries", count.ToString("N0")];
    }

    public static string NameOf(this IStringLocalizer<App> l, CommunityPrivacyType privacy)
    {
        return privacy switch
        {
            CommunityPrivacyType.Private => l["Private"],
            CommunityPrivacyType.PublicWithCode => l["Invite Required"],
            _ => l["Communities: Public"]
        };
    }

    public static string? NameOf(this IStringLocalizer<App> l, CommunityRole? role)
    {
        return role switch
        {
            CommunityRole.Creator => l["Creator"].Value,
            CommunityRole.Admin => l["Communities: Admin"].Value,
            _ => null
        };
    }

    public static string Ago(this IStringLocalizer<App> l, TimeSpan ago)
    {
        return ago.TotalMinutes < 1 ? l["just now"] : l["{0} ago", l.Short(ago)];
    }

    public static string Short(this IStringLocalizer<App> l, TimeSpan span)
    {
        return span.TotalHours < 1 ? l["Communities: {0}m", Math.Max(1, (int)span.TotalMinutes)]
            : span.TotalDays < 1 ? l["Communities: {0}h", (int)span.TotalHours]
            : span.TotalDays < DaysInAWeek ? l["{0}d", (int)span.TotalDays]
            : l["{0}w", (int)span.TotalDays / DaysInAWeek];
    }

    public static string Passed(this IStringLocalizer<App> l, bool isFirst, int passes, int upscores)
    {
        return isFirst
            ? l["First import on this mix"]
            : string.Join(" · ", new[]
            {
                passes == 0 ? null : passes == 1 ? l["{0} new pass", 1] : l["{0} new passes", passes.ToString("N0")],
                upscores == 0 ? null : upscores == 1 ? l["{0} upscore", 1] : l["{0} upscores", upscores.ToString("N0")]
            }.OfType<LocalizedString>());
    }
}

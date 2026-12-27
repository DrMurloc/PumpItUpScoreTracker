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
        if (ago.TotalMinutes < 1) return l["just now"];
        var size = ago.TotalHours < 1 ? l["Communities: {0}m", (int)ago.TotalMinutes]
            : ago.TotalDays < 1 ? l["Communities: {0}h", (int)ago.TotalHours]
            : ago.TotalDays < DaysInAWeek ? l["{0}d", (int)ago.TotalDays]
            : l["{0}w", (int)ago.TotalDays / DaysInAWeek];
        return l["{0} ago", size.Value];
    }
}

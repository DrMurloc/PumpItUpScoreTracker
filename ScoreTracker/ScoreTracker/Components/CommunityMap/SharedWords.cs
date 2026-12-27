using System.Globalization;
using Microsoft.Extensions.Localization;
using ScoreTracker.Communities.Contracts;

namespace ScoreTracker.Web.Components.CommunityMap;

public static class SharedWords
{
    public static Dictionary<string, object> Of(IEnumerable<ActivityStat> stats, IStringLocalizer<App> l)
    {
        return new Dictionary<string, object>
        {
            ["culture"] = CultureInfo.CurrentCulture.Name,
            ["stats"] = stats.ToDictionary(stat => stat.ToString(), stat => StatWords.Of(stat, l)),
            ["players"] = Both(l["Communities: {0} player"], l["Leaderboards: {0} players"]),
            ["newPasses"] = Both(l["{0} new pass"], l["{0} new passes"]),
            ["upscores"] = Both(l["{0} upscore"], l["{0} upscores"]),
            ["firstImport"] = l["First import on this mix"].Value,
            ["ago"] = l["{0} ago"].Value,
            ["justNow"] = l["just now"].Value,
            ["minutes"] = l["Communities: {0}m"].Value,
            ["hours"] = l["Communities: {0}h"].Value,
            ["days"] = l["{0}d"].Value,
            ["weeks"] = l["{0}w"].Value
        };
    }

    public static string[] Both(LocalizedString one, LocalizedString many)
    {
        return [one, many];
    }
}

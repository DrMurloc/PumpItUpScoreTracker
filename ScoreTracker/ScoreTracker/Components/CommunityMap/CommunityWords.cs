using Microsoft.Extensions.Localization;
using ScoreTracker.Communities.Contracts;

namespace ScoreTracker.Web.Components.CommunityMap;

public static class CommunityWords
{
    public static object Of(IEnumerable<ActivityStat> stats, IStringLocalizer<App> l)
    {
        return new Dictionary<string, object>(SharedWords.Of(stats, l))
        {
            ["upInAWeek"] = SharedWords.Both(l["up {0} place in 7 days"], l["up {0} places in 7 days"]),
            ["showTheRow"] = l["{0} show the row"].Value,
            ["clock"] = l["{0} in {1}"].Value,
            ["reached"] = l["Communities: Reached {0}"].Value,
            ["theLastBy"] = l["{0}, the last by {1}"].Value,
            ["covers"] = l["Last 7 days"].Value,
            ["showMore"] = l["Show {0} more"].Value,
            ["noSessionsYet"] = l["The next session here is the first on this page."].Value,
            ["nobodyThatDay"] = new Dictionary<string, string>
            {
                [nameof(ActivityStat.Played)] = l["Nobody played that day."],
                [nameof(ActivityStat.Titles)] = l["No titles that day."],
                [nameof(ActivityStat.Pumbility)] = l["No PUMBILITY that day."],
                [nameof(ActivityStat.Passes)] = l["No passes that day."],
                [nameof(ActivityStat.Folders)] = l["No folders cleared that day."],
                [nameof(ActivityStat.Levels)] = l["No levels reached that day."]
            }
        };
    }
}

using Microsoft.Extensions.Localization;
using ScoreTracker.Communities.Contracts;
using static ScoreTracker.Web.Components.CommunityMap.SharedWords;

namespace ScoreTracker.Web.Components.CommunityMap;

public static class MapWords
{
    public static object Of(IEnumerable<ActivityStat> stats, IStringLocalizer<App> l)
    {
        return new Dictionary<string, object>(SharedWords.Of(stats, l))
        {
            ["inCountries"] = Both(l["in {0} country"], l["in {0} countries"]),
            ["inStates"] = Both(l["in {0} state"], l["in {0} states"]),
            ["lede"] = new
            {
                Now = new
                {
                    Played = Both(l["Communities: {0} played today, {1} in 7 days. (one)"], l["{0} played today, {1} in 7 days."]),
                    PlayedIn = Both(l["Communities: {0} played today, {1} in 7 days, {2}. (one)"], l["{0} played today, {1} in 7 days, {2}."]),
                    Earned = l["{0} in 7 days, by {1}."].Value,
                    None = l["{0} in 7 days."].Value
                },
                Today = new
                {
                    Played = Both(l["Communities: {0} played today. (one)"], l["{0} played today."]),
                    PlayedIn = Both(l["Communities: {0} played today, {1}. (one)"], l["{0} played today, {1}."]),
                    Earned = l["{0} today, by {1}."].Value,
                    None = l["{0} today."].Value
                },
                Yesterday = new
                {
                    Played = Both(l["Communities: {0} played yesterday. (one)"], l["{0} played yesterday."]),
                    PlayedIn = Both(l["Communities: {0} played yesterday, {1}. (one)"], l["{0} played yesterday, {1}."]),
                    Earned = l["{0} yesterday, by {1}."].Value,
                    None = l["{0} yesterday."].Value
                },
                OnADay = new
                {
                    Played = Both(l["Communities: {0} played on {1}. (one)"], l["{0} played on {1}."]),
                    PlayedIn = Both(l["Communities: {0} played on {1}, {2}. (one)"], l["{0} played on {1}, {2}."]),
                    Earned = l["{0} on {1}, by {2}."].Value,
                    None = l["Communities: {0} on {1}."].Value
                }
            },
            ["covers"] = l["Last 7 days"].Value,
            ["coversOf"] = l["Communities: last 7 days"].Value,
            ["said"] = new
            {
                PlayedLately = Both(l["Communities: {0} played in the last 7 days (one)"], l["{0} played in the last 7 days"]),
                PlayedThatDay = Both(l["Communities: {0} played that day (one)"], l["{0} played that day"]),
                NobodyLately = l["nobody played in the last 7 days"].Value,
                Lately = l["{0} in the last 7 days"].Value,
                ThatDay = l["{0} that day"].Value
            },
            ["card"] = new
            {
                Lately = Both(l["Communities: {0} played in the last 7 days. (one)"], l["{0} played in the last 7 days."]),
                LatelyAndToday = Both(l["Communities: {0} played in the last 7 days, {1} today. (one)"], l["{0} played in the last 7 days, {1} today."]),
                Last = l["The last {0} ago."].Value,
                LastJustNow = l["The last just now."].Value,
                LitBy = l["Lit by {0}, {1}."].Value,
                LitByIn = l["Lit by {0}, {1}, {2}."].Value,
                Sessions = Both(l["{0} session in 7 days"], l["{0} sessions in 7 days"]),
                LastSession = l["The last session came in {0} ago."].Value,
                NextSession = l["The next session here turns the lights on."].Value,
                NobodyOn = l["Nobody played on {0}."].Value,
                Clock = l["{0} in {1}"].Value
            },
            ["nobodyThatDay"] = l["Nobody played that day."].Value
        };
    }
}

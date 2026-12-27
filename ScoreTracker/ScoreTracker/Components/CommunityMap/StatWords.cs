using Microsoft.Extensions.Localization;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.CommunityMap;

public sealed record StatWords(string One, string Many, string Bare, string? None = null, string? NoneAtTheStart = null)
{
    public string For(double sum)
    {
        return sum == 1 ? One : Many;
    }

    public string Alone(double sum)
    {
        return Alone(For(sum));
    }

    public static string Alone(string words)
    {
        return words.Replace("{0}", "").Trim();
    }

    public static string Figure(ActivityStat stat, double sum)
    {
        return stat switch
        {
            ActivityStat.Played => sum.ToString("N0"),
            ActivityStat.Pumbility => $"+{PumbilityFormat.Gain(sum)}",
            _ => $"+{sum:N0}"
        };
    }

    public static string? Phrase(ActivityStat stat, double sum, IStringLocalizer<App> l)
    {
        return sum == 0 ? null : Of(stat, l).For(sum).Replace("{0}", Figure(stat, sum));
    }

    public static StatWords Of(ActivityStat stat, IStringLocalizer<App> l)
    {
        return stat switch
        {
            ActivityStat.Titles => new StatWords(l["{0} title"], l["Communities: {0} titles"], l["Communities: titles"],
                l["Communities: no titles"], l["No titles"]),
            ActivityStat.Pumbility => new StatWords(l["{0} PUMBILITY"], l["{0} PUMBILITY"], l["PUMBILITY"],
                l["Communities: no PUMBILITY"], l["No PUMBILITY"]),
            ActivityStat.Passes => new StatWords(l["Communities: {0} pass"], l["Communities: {0} passes"],
                l["Communities: passes"], l["Communities: no passes"], l["No passes"]),
            ActivityStat.Folders => new StatWords(l["{0} folder cleared"], l["{0} folders cleared"], l["folders cleared"],
                l["Communities: no folders cleared"], l["No folders cleared"]),
            ActivityStat.Levels => new StatWords(l["{0} level reached"], l["{0} levels reached"], l["levels reached"],
                l["Communities: no levels reached"], l["No levels reached"]),
            _ => new StatWords(l["Communities: {0} played (one)"], l["Communities: {0} played"], l["Communities: played"])
        };
    }
}

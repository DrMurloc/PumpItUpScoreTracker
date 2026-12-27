using Microsoft.Extensions.Localization;
using ScoreTracker.CommunityTools.Contracts;

namespace ScoreTracker.Web.Components.CommunityTools.Wires;

public static class Refusal
{
    public static string InWords(Exception problem, IStringLocalizer<App> l)
    {
        return problem is CommunityToolsException refused ? refused.Message : l["That didn’t work."];
    }
}

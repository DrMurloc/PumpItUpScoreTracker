using Microsoft.Extensions.Localization;
using ScoreTracker.CommunityTools.Contracts;

namespace ScoreTracker.Web.Components.CommunityTools.Wires;

public static class Refusal
{
    public static string InWords(Exception problem, IStringLocalizer<App> l)
    {
        return problem switch
        {
            PrivateWebhookAddressException => l["That address is on a private network, so PIU Scores won’t deliver to it. Use a public hostname, or run PIU Scores locally to develop against localhost."],
            PlayersAreConnectedException => l["Community Tools: Locked: every connected player must agree to it individually, so this can only be turned on while no one is connected."],
            CommunityToolsException refused => refused.Message,
            _ => l["That didn’t work."]
        };
    }
}

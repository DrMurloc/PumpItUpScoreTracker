using System.Web;

namespace ScoreTracker.Web.Components.SessionsPage;

public static class SessionsAddress
{
    private const string Session = "session";
    private const string Options = "options";

    public static string Of(Guid player) => $"/Player/{player}/Sessions";

    public static string Of(Guid player, SkylineSession session) => $"{Of(player)}?{Session}={session.Id}";

    public static string WithTheOptionsOpen(Guid player) => $"{Of(player)}?{Options}=open";

    public static bool AsksForTheOptions(string address) => HttpUtility.ParseQueryString(new Uri(address).Query)[Options] != null;

    public static Guid? SessionIn(string address) => Guid.TryParse(HttpUtility.ParseQueryString(new Uri(address).Query)[Session], out var id) ? id : null;
}

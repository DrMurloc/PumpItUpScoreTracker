using System.Web;

namespace ScoreTracker.Web.Components.SessionsPage;

public static class SessionsAddress
{
    private const string Session = "session";

    public static string Of(Guid player) => $"/Player/{player}/Sessions";

    public static string Of(Guid player, SkylineSession session) => $"{Of(player)}?{Session}={session.Id}";

    public static Guid? SessionIn(string address) => Guid.TryParse(HttpUtility.ParseQueryString(new Uri(address).Query)[Session], out var id) ? id : null;
}

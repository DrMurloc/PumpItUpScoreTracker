namespace ScoreTracker.Web.Components.CommunityTools.Wires;

public static class WebLink
{
    public static bool IsOne(string words) =>
        Uri.TryCreate(words, UriKind.Absolute, out var address) && (address.Scheme == Uri.UriSchemeHttps || address.Scheme == Uri.UriSchemeHttp);
}

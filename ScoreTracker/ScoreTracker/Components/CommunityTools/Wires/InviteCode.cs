namespace ScoreTracker.Web.Components.CommunityTools.Wires;

public static class InviteCode
{
    public static bool TryRead(string entry, out Guid code)
    {
        code = Guid.Empty;
        if (string.IsNullOrWhiteSpace(entry)) return false;

        var tail = entry.Trim().TrimEnd('/');
        var slash = tail.LastIndexOf('/');
        if (slash >= 0) tail = tail[(slash + 1)..];
        return Guid.TryParse(tail, out code);
    }
}

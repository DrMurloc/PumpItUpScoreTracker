namespace ScoreTracker.Web.Services;

public static class FormOrigin
{
    public static bool IsThisSite(string? origin, string? host)
    {
        return !string.IsNullOrEmpty(host)
               && Uri.TryCreate(origin, UriKind.Absolute, out var uri)
               && string.Equals(uri.Authority, host, StringComparison.OrdinalIgnoreCase);
    }
}

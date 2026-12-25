namespace ScoreTracker.Web.Services;

public static class LivePage
{
    public static bool IsUpAlready(HttpRequest request)
    {
        return request.Headers.Accept.ToString().Contains("blazor-enhanced-nav=on", StringComparison.Ordinal);
    }
}

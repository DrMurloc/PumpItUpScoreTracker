using Microsoft.AspNetCore.Authentication;

namespace ScoreTracker.Web.Services;

public static class SignInReturnUrl
{
    public const string QueryKey = "returnUrl";

    private static readonly string[] SignInPaths = { "/Login", "/Welcome", "/PiuGameLogin", "/Setup" };

    public static string? Sanitize(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !IsLocal(url)) return null;

        var path = url.Split('?', '#')[0].TrimEnd('/');
        return SignInPaths.Any(p => path.Equals(p, StringComparison.OrdinalIgnoreCase)
                                    || path.StartsWith(p + "/", StringComparison.OrdinalIgnoreCase))
            ? null
            : url;
    }

    public static string? Of(AuthenticationProperties? properties)
    {
        string? url = null;
        properties?.Items.TryGetValue(QueryKey, out url);
        return Sanitize(url);
    }

    public static string Append(string path, string? returnUrl)
    {
        return string.IsNullOrEmpty(returnUrl)
            ? path
            : $"{path}{(path.Contains('?') ? '&' : '?')}{QueryKey}={Uri.EscapeDataString(returnUrl)}";
    }

    private static bool IsLocal(string url)
    {
        if (url[0] != '/') return false;
        if (url.Length == 1) return true;
        if (url[1] == '/' || url[1] == '\\') return false;
        return !url.Any(char.IsControl);
    }
}

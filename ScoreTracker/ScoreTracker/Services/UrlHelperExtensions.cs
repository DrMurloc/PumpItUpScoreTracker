using Microsoft.AspNetCore.Mvc;

namespace ScoreTracker.Web.Services;

public static class UrlHelperExtensions
{
    public static string OnThisSite(this IUrlHelper url, string? address)
    {
        return url.IsLocalUrl(address) ? address! : "/";
    }
}

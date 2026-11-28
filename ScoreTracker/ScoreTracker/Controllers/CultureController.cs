using Microsoft.AspNetCore.Mvc;
using ScoreTracker.Domain.Records;
using ScoreTracker.Web.Services.Localization;

namespace ScoreTracker.Web.Controllers;

[Route("[controller]")]
[ApiExplorerSettings(IgnoreApi = true)]
public class CultureController : Controller
{
    [HttpGet("Set")]
    public IActionResult Set([FromQuery(Name = "culture")] string? culture,
        [FromQuery(Name = "redirectUrl")] string? redirectUri)
    {
        if (SupportedCultures.IsSupported(culture))
            CultureCookie.Write(HttpContext.Response, CultureCookie.ValueFor(culture!));

        return LocalRedirect(Target(redirectUri));
    }

    /// <summary>
    ///     The other half of Automatic: the saved setting is removed by the picker, and this
    ///     drops the cached cookie so the browser decides again from the very next request. A
    ///     circuit cannot delete a cookie, so this has to be a navigation.
    /// </summary>
    [HttpGet("Clear")]
    public IActionResult Clear([FromQuery(Name = "redirectUrl")] string? redirectUri)
    {
        CultureCookie.Clear(HttpContext.Response);

        return LocalRedirect(Target(redirectUri));
    }

    private string Target(string? redirectUri)
    {
        return Url.IsLocalUrl(redirectUri) ? redirectUri! : "/";
    }
}
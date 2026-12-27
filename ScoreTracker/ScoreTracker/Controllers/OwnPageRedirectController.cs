using Microsoft.AspNetCore.Mvc;
using ScoreTracker.Components;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Controllers;

[ApiExplorerSettings(IgnoreApi = true)]
public sealed class OwnPageRedirectController(ICurrentUserAccessor currentUser, FeatureGate features) : Controller
{
    public const string Me = "Me";

    [HttpGet($"/Player/{Me}")]
    [HttpGet($"/Player/{Me}/{{page}}")]
    public IActionResult Open(string? page)
    {
        var rest = page == null ? string.Empty : $"/{Uri.EscapeDataString(page)}";
        return LocalRedirect(currentUser.IsLoggedIn
            ? $"/Player/{currentUser.User.Id}{rest}"
            : SignInReturnUrl.Append("/Login", $"/Player/{Me}{rest}"));
    }

    [HttpGet("/Recap/{edition}")]
    [HttpGet($"/Player/{Me}/Recap/{{edition}}")]
    public IActionResult OpenRecap(string edition)
    {
        if (RecapEditions.All.FirstOrDefault(e => e.Key == edition) is not { } asked || !features.IsOn(asked.Toggle)) return NotFound();

        return LocalRedirect(currentUser.IsLoggedIn
            ? $"/Player/{currentUser.User.Id}/Recap/{asked.Key}"
            : SignInReturnUrl.Append("/Login", $"/Recap/{asked.Key}"));
    }
}

using Microsoft.AspNetCore.Mvc;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Controllers;

[ApiExplorerSettings(IgnoreApi = true)]
public sealed class OwnPageRedirectController(ICurrentUserAccessor currentUser) : Controller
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
}

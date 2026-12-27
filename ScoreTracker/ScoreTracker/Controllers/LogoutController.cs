using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Events;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Application.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Web.Accessors;
using ScoreTracker.Web.Components.Account;
using ScoreTracker.Web.Security;
using ScoreTracker.Web.Services;
using System.Text.RegularExpressions;

namespace ScoreTracker.Web.Controllers;

[Route("[controller]")]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class LogoutController : Controller
{
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IMediator _mediator;

    public LogoutController(IMediator mediator,
        ICurrentUserAccessor currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
    }

    [HttpGet("Refresh")]
    public async Task<IActionResult> Refresh()
    {
        if (!_currentUser.IsLoggedIn) return BadRequest("Not logged in");
        var user = await _mediator.Send(new GetUserByIdQuery(_currentUser.User.Id));

        if (user == null) return BadRequest("User was not found");

        await _currentUser.SetCurrentUser(user);
        return Ok();
    }

    [HttpGet("")]
    public async Task<IActionResult> LogOut()
    {
        var leaves = WhoLeaves();
        HttpContext.Response.Cookies.Delete(
            CookieRequestCultureProvider.DefaultCookieName);
        await HttpContext.SignOutAsync();
        if (leaves == null) return Redirect("/Login");
        Response.Headers.CacheControl = "no-store";
        return Content(PageThatForgetsWhere(leaves.Id), "text/html; charset=utf-8");
    }

    [HttpGet("Leaving")]
    public async Task<IActionResult> Leave([FromServices] IFeatureToggleReader toggles)
    {
        if (WhoLeaves() is { } leaves && toggles.IsOnFor(FeatureToggle.AccountPage, leaves)
                                      && await _mediator.Send(new GetPendingAccountDeletionQuery(leaves.Id)) is { } pending)
            TempData[LeavingLine.LastDay] = DateOnly.FromDateTime(pending.PurgeAfter.LocalDateTime).DayNumber;

        return await LogOut();
    }

    [HttpGet("Merged")]
    public Task<IActionResult> LeaveForTheAccountKept([FromServices] LeftForThePlayer left)
    {
        if (WhoLeaves() is { } leaves && left.Take<AccountKeptInstead>(leaves.Id) is { } kept)
            TempData[KeptLine.Name] = new[] { kept.Name };

        return LogOut();
    }

    private User? WhoLeaves()
    {
        return _currentUser.IsLoggedIn
            ? _currentUser.User
            : HttpContext.Features.Get<EndedSignIn>()?.Principal.GetUser();
    }

    private static string PageThatForgetsWhere(Guid account)
    {
        return $$"""
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset="utf-8" />
                <title>PIU Scores</title>
                <noscript><meta http-equiv="refresh" content="0;url=/Login" /></noscript>
            </head>
            <body>
            <script>
                try {
                    localStorage.removeItem('recent-pages:{{account}}');
                } catch {
                }
                location.replace('/Login');
            </script>
            </body>
            </html>
            """;
    }
}
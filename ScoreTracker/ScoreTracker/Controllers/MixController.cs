using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Controllers;

[Route("[controller]")]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class MixController : Controller
{
    private const string MixSettingKey = "Universal__CurrentMix";
    private static readonly string[] MixesLookedAt = ["Mixes", "FilterFrom"];
    private static readonly TimeSpan CookieLifetime = TimeSpan.FromDays(30);

    private readonly ICurrentUserAccessor _currentUser;
    private readonly IMediator _mediator;

    public MixController(IMediator mediator, ICurrentUserAccessor currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
    }

    /// <summary>
    ///     Switches the mix and goes on to redirectUrl. With stay, it goes back to the page the
    ///     press came from instead, at the address that page has by then: a filter may have
    ///     changed it since the link was drawn.
    /// </summary>
    [HttpGet("Set")]
    public async Task<IActionResult> Set([FromQuery(Name = "mix")] string? mix,
        [FromQuery(Name = "redirectUrl")] string? redirectUrl, [FromQuery(Name = "stay")] bool stay = false)
    {
        if (Enum.TryParse<MixEnum>(mix, out var parsed) && Enum.IsDefined(parsed))
        {
            if (_currentUser.IsLoggedIn)
                await _mediator.Send(new SaveUserUiSettingCommand(MixSettingKey, parsed.ToString()));

            Response.Cookies.Append(ShellModelFactory.MixCookieName, parsed.ToString(), new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.Add(CookieLifetime),
                IsEssential = true,
                SameSite = SameSiteMode.Lax
            });
        }

        return LocalRedirect(Url.OnThisSite(stay ? WithoutTheMixesLookedAt(PageOfThePress() ?? redirectUrl) : redirectUrl));
    }

    private string? PageOfThePress()
    {
        var page = Request.Headers.Referer.ToString();
        if (!FormOrigin.IsThisSite(page, Request.Host.Value)) return null;

        var address = new Uri(page).PathAndQuery;
        return Url.IsLocalUrl(address) ? address : null;
    }

    private static string? WithoutTheMixesLookedAt(string? address)
    {
        if (address?.Split('?', 2) is not [var path, var query]) return address;
        var keys = QueryHelpers.ParseQuery(query);
        return MixesLookedAt.Count(keys.Remove) > 0 ? ChartListAddress.PastAnOldRedirect(QueryHelpers.AddQueryString(path, keys)) : address;
    }
}

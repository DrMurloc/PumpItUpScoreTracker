using System.Security.Authentication;
using System.Security.Claims;
using System.Text.RegularExpressions;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Events;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Application.Commands;
using ScoreTracker.Application.Queries;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Configuration;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Localization;

namespace ScoreTracker.Web.Controllers;

[Route("[controller]")]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class LoginController : Controller
{
    /// <summary>The credential-based provider's name, as stored on external logins and routed.</summary>
    private const string PiuGameProvider = "PiuGame";

    private static readonly ISet<string> AllowedProviders =
        new HashSet<string>(new[] { "Discord", "Google", "Facebook" }, StringComparer.OrdinalIgnoreCase);

    private readonly ICurrentUserAccessor _currentUser;
    private readonly IMediator _mediator;
    private readonly IOptions<DevAuthConfiguration> _devAuth;
    private readonly AccountProofService _proofs;

    public LoginController(IMediator mediator,
        ICurrentUserAccessor currentUser,
        IOptions<DevAuthConfiguration> devAuth,
        AccountProofService proofs)
    {
        _mediator = mediator;
        _currentUser = currentUser;
        _devAuth = devAuth;
        _proofs = proofs;
    }


    [HttpGet("{providerName}")]
    public async Task<IActionResult> SignIn([FromRoute] string providerName, [FromQuery] string? returnUrl)
    {
        if (!AllowedProviders.Contains(providerName)) return BadRequest("Invalid provider name");


        if (!await HttpContext.IsProviderSupportedAsync(providerName)) return BadRequest();

        return Challenge(WithReturnUrl(new AuthenticationProperties
        {
            RedirectUri = $"/Login/{providerName}/Callback"
        }, returnUrl), providerName);
    }

    /// <summary>
    ///     Carries the return address through the provider round trip in the properties the
    ///     callback reads back. Dropped when it is not a path on this site.
    /// </summary>
    private AuthenticationProperties WithReturnUrl(AuthenticationProperties properties, string? returnUrl)
    {
        var back = SignInReturnUrl.Sanitize(returnUrl);
        if (back is not null) properties.Items[SignInReturnUrl.QueryKey] = back;
        return properties;
    }

    private string? ReturnUrlOf(AuthenticateResult result)
    {
        string? returnUrl = null;
        result.Ticket?.Properties.Items.TryGetValue(SignInReturnUrl.QueryKey, out returnUrl);
        return SignInReturnUrl.Sanitize(returnUrl);
    }

    [HttpGet("{providerName}/Callback")]
    public async Task<IActionResult> ExternalCallback([FromRoute] string providerName)
    {
        if (!AllowedProviders.Contains(providerName)) return BadRequest("Invalid provider name");

        var authenticateResult = await HttpContext.AuthenticateAsync(providerName);

        if (authenticateResult.Principal == null) return BadRequest("Principal was missing");

        var returnUrl = ReturnUrlOf(authenticateResult);

        var principal = authenticateResult.Principal;

        var id = principal.FindFirst(ClaimTypes.NameIdentifier)
            ?.Value ?? "";
        var name = principal.FindFirst(ClaimTypes.Name)?.Value ??
                   "Unknown Name";
        await HttpContext.SignOutAsync("ExternalAuthentication");

        // Signing in drops the anonymous language cookie (docs/design/culture-resolution.md §3).
        // It is a cache of the browser header for visitors with nowhere to store a choice, and
        // there is no anonymous language picker for it to be anything else. Left in place it
        // outranks the browser for an account that has chosen no language — pinning whichever
        // browser they first arrived in, permanently, since a signed-in request never rewrites it.
        var user = await _mediator.Send(new GetUserByExternalLoginQuery(id, providerName),
            HttpContext.RequestAborted);

        var isNewUser = false;

        if (user == null)
        {
            isNewUser = true;
            user = await _mediator.Send(new CreateUserCommand(name), HttpContext.RequestAborted);
            await _mediator.Send(new CreateExternalLoginCommand(user.Id, id, providerName),
                HttpContext.RequestAborted);
        }

        await _currentUser.SetCurrentUser(user);
        CultureCookie.Clear(HttpContext.Response);

        var url = isNewUser ? SetupUrl(providerName, returnUrl) : returnUrl;

        return LocalRedirect(url ?? "/");
    }

    /// <summary>
    ///     Where a brand-new account lands: the setup step, told which sign-in filled its
    ///     username in so the field can say so, and carrying the page the visitor started from,
    ///     which setup's Continue goes back to instead of the home page
    ///     (docs/design/new-user-setup.md D13).
    /// </summary>
    private static string SetupUrl(string providerName, string? returnUrl = null)
    {
        return SignInReturnUrl.Append($"/Setup?from={Uri.EscapeDataString(providerName)}", returnUrl);
    }

    // PIUGAME is credential-based, not OAuth: the literal routes below win over the
    // {providerName} templates, so it never enters the Challenge pipeline. The GET only
    // redirects to the Blazor form; the POST is the actual sign-in (cookies can only be
    // issued from an HTTP request, never over the Blazor circuit).
    [HttpGet("PiuGame")]
    public IActionResult PiuGameForm()
    {
        return LocalRedirect("/PiuGameLogin");
    }

    [HttpPost("PiuGame")]
    public async Task<IActionResult> PiuGameLogin([FromForm] string? username, [FromForm] string? password,
        [FromForm] string? returnUrl)
    {
        if (!FormOrigin.IsThisSite(Request.Headers.Origin.ToString(), Request.Host.Value)) return BadRequest();
        returnUrl = SignInReturnUrl.Sanitize(returnUrl);
        var backToForm = SignInReturnUrl.Append("/PiuGameLogin", returnUrl);
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return LocalRedirect(AppendError(backToForm, "Invalid"));

        OfficialMirror.Contracts.PiuGameAccountIdentity identity;
        try
        {
            identity = await _mediator.Send(new GetPiuGameAccountIdentityQuery(username, password),
                HttpContext.RequestAborted);
        }
        catch (InvalidCredentialException)
        {
            return LocalRedirect(AppendError(backToForm, "Invalid"));
        }
        catch (NoGameAccountAssociatedException)
        {
            // Authenticated fine, but no game profile/card on the account yet — the
            // launch-week state for everyone on a brand-new mix's site. Distinct message so
            // users don't retype a password that already worked.
            return LocalRedirect(AppendError(backToForm, "NoGameAccount"));
        }
        catch (HttpRequestException)
        {
            return LocalRedirect(AppendError(backToForm, "Unavailable"));
        }

        var resolution = await _mediator.Send(new ResolveExternalUserCommand(PiuGameProvider,
                identity.GetLoginAliases().ToArray(), identity.GameTag, identity.GameTag, identity.ProfileImage),
            HttpContext.RequestAborted);

        await _currentUser.SetCurrentUser(resolution.User);
        CultureCookie.Clear(HttpContext.Response);

        // Aliases held by a different account were proven by the same credentials — record
        // that so a drifted-identifier merge is friction-free.
        foreach (var alias in identity.GetLoginAliases())
        {
            var aliasOwner = await _mediator.Send(new GetUserByExternalLoginQuery(alias, PiuGameProvider),
                HttpContext.RequestAborted);
            if (aliasOwner != null && aliasOwner.Id != resolution.User.Id)
                _proofs.RecordProof(resolution.User.Id, aliasOwner.Id);
        }

        // The game-tag doorway lives on the setup step itself, as an invitation the player can
        // walk past. A tag is self-reported and non-unique, so a match cannot be allowed to
        // decide where a brand-new account lands — every new account goes to setup, and setup
        // asks the question.
        if (resolution.IsNew) return LocalRedirect(SetupUrl(PiuGameProvider, returnUrl));

        return LocalRedirect(string.IsNullOrWhiteSpace(returnUrl) ? "/" : returnUrl);
    }

    private static string AppendError(string url, string error)
    {
        return url + (url.Contains('?') ? "&" : "?") + $"error={error}";
    }

    [HttpGet("{providerName}/Link")]
    public async Task<IActionResult> LinkSignIn([FromRoute] string providerName, [FromQuery] string? returnUrl)
    {
        if (!AllowedProviders.Contains(providerName)) return BadRequest("Invalid provider name");
        if (!_currentUser.IsLoggedIn) return LocalRedirect("/Login");

        if (!await HttpContext.IsProviderSupportedAsync(providerName)) return BadRequest();

        return Challenge(WithReturnUrl(new AuthenticationProperties
        {
            RedirectUri = $"/Login/{providerName}/Link/Callback"
        }, returnUrl), providerName);
    }

    [HttpGet("{providerName}/Link/Callback")]
    public async Task<IActionResult> LinkCallback([FromRoute] string providerName)
    {
        if (!AllowedProviders.Contains(providerName)) return BadRequest("Invalid provider name");
        if (!_currentUser.IsLoggedIn) return LocalRedirect("/Login");

        var authenticateResult = await HttpContext.AuthenticateAsync(providerName);

        if (authenticateResult.Principal == null) return BadRequest("Principal was missing");

        var id = authenticateResult.Principal.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";
        var returnUrl = ReturnUrlOf(authenticateResult);

        await HttpContext.SignOutAsync("ExternalAuthentication");

        var owner = await _mediator.Send(new GetUserByExternalLoginQuery(id, providerName),
            HttpContext.RequestAborted);

        string result;
        if (owner == null)
        {
            await _mediator.Send(new CreateExternalLoginCommand(_currentUser.User.Id, id, providerName),
                HttpContext.RequestAborted);
            result = "Linked";
        }
        else if (owner.Id == _currentUser.User.Id)
        {
            result = "AlreadyLinked";
        }
        else
        {
            // The user just completed the other account's OAuth flow — that IS proof of
            // control, so the collision notice can offer a friction-free merge.
            _proofs.RecordProof(_currentUser.User.Id, owner.Id);
            return LocalRedirect(
                $"/Account?linkResult=Conflict&linkProvider={providerName}&mergeWith={owner.Id}");
        }

        // A page that asked for the link shows the linked account itself; without one, the Account
        // page reports the result.
        return LocalRedirect(returnUrl ?? $"/Account?linkResult={result}&linkProvider={providerName}");
    }

    // Verify mode: completes a provider's flow to prove control of whatever account owns that
    // external login, WITHOUT touching the current session — the merge wizard's prove step.
    [HttpGet("{providerName}/Verify")]
    public async Task<IActionResult> VerifySignIn([FromRoute] string providerName, [FromQuery] string? returnUrl)
    {
        if (!AllowedProviders.Contains(providerName)) return BadRequest("Invalid provider name");
        if (!_currentUser.IsLoggedIn) return LocalRedirect("/Login");

        if (!await HttpContext.IsProviderSupportedAsync(providerName)) return BadRequest();

        var properties = new AuthenticationProperties { RedirectUri = $"/Login/{providerName}/Verify/Callback" };
        if (!string.IsNullOrWhiteSpace(returnUrl)) properties.Items["returnUrl"] = returnUrl;

        return Challenge(properties, providerName);
    }

    [HttpGet("{providerName}/Verify/Callback")]
    public async Task<IActionResult> VerifyCallback([FromRoute] string providerName)
    {
        if (!AllowedProviders.Contains(providerName)) return BadRequest("Invalid provider name");
        if (!_currentUser.IsLoggedIn) return LocalRedirect("/Login");

        var authenticateResult = await HttpContext.AuthenticateAsync(providerName);

        if (authenticateResult.Principal == null) return BadRequest("Principal was missing");

        var returnUrl = "";
        authenticateResult.Ticket?.Properties.Items.TryGetValue("returnUrl", out returnUrl);

        var id = authenticateResult.Principal.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";

        await HttpContext.SignOutAsync("ExternalAuthentication");

        var owner = await _mediator.Send(new GetUserByExternalLoginQuery(id, providerName),
            HttpContext.RequestAborted);
        if (owner != null) _proofs.RecordProof(_currentUser.User.Id, owner.Id);

        return LocalRedirect(string.IsNullOrWhiteSpace(returnUrl) ? "/Account" : returnUrl);
    }

    // DevAuth backdoor (cherry-picked from the Phase-1 local-dev slice): environment-config
    // gated login without OAuth. Both endpoints 404 unless DevAuth:Enabled is true, which
    // only the local Aspire/dev configuration sets.
    [HttpPost("Dev")]
    public async Task<IActionResult> DevLogin([FromForm] Guid userId)
    {
        if (!_devAuth.Value.Enabled) return NotFound();

        var user = await _mediator.Send(new GetUserByIdQuery(userId), HttpContext.RequestAborted);
        if (user == null) return BadRequest("User not found");

        await _currentUser.SetCurrentUser(user);
        CultureCookie.Clear(HttpContext.Response);
        return LocalRedirect(await DevLandingPage());
    }

    [HttpPost("Dev/Bootstrap")]
    public async Task<IActionResult> DevLoginBootstrap()
    {
        if (!_devAuth.Value.Enabled) return NotFound();

        var user = await _mediator.Send(new CreateUserCommand("Dev User"), HttpContext.RequestAborted);
        await _currentUser.SetCurrentUser(user);
        CultureCookie.Clear(HttpContext.Response);
        // A bootstrapped dev account is a new account, so it walks the real flow — but only
        // once the catalog exists, since setup is pointless on a database with no charts.
        var landing = await DevLandingPage();
        return LocalRedirect(landing == "/" ? SetupUrl("Dev") : landing);
    }

    // An empty local catalog means setup isn't finished — land back on the setup page
    // instead of Welcome/home, which can't render anything useful yet.
    private async Task<string> DevLandingPage()
    {
        var hasCharts = (await _mediator.Send(new GetChartsQuery(MixEnum.Phoenix), HttpContext.RequestAborted)).Any();
        return hasCharts ? "/" : "/Dev/Populate";
    }
}

public static class HttpContextExtensions
{
    public static async Task<AuthenticationScheme[]> GetExternalProvidersAsync(this HttpContext context)
    {
        if (context == null) throw new ArgumentNullException(nameof(context));

        var schemes = context.RequestServices.GetRequiredService<IAuthenticationSchemeProvider>();

        return (from scheme in await schemes.GetAllSchemesAsync()
            where !string.IsNullOrEmpty(scheme.DisplayName)
            select scheme).ToArray();
    }

    public static async Task<bool> IsProviderSupportedAsync(this HttpContext context, string provider)
    {
        if (context == null) throw new ArgumentNullException(nameof(context));

        return (from scheme in await context.GetExternalProvidersAsync()
            where string.Equals(scheme.Name, provider, StringComparison.OrdinalIgnoreCase)
            select scheme).Any();
    }
}
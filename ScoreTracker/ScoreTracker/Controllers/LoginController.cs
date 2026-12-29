using System.Security.Authentication;
using System.Security.Claims;
using System.Text.RegularExpressions;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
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
using ScoreTracker.Web.Security;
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
    ///     (SETUP-001, SETUP-009, SIGNIN-008).
    /// </summary>
    private static string SetupUrl(string providerName, string? returnUrl = null)
    {
        return SignInReturnUrl.Append($"/Setup?from={Uri.EscapeDataString(providerName)}", returnUrl);
    }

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

        foreach (var alias in identity.GetLoginAliases())
        {
            var aliasOwner = await _mediator.Send(new GetUserByExternalLoginQuery(alias, PiuGameProvider),
                HttpContext.RequestAborted);
            if (aliasOwner != null && aliasOwner.Id != resolution.User.Id)
                _proofs.RecordProof(resolution.User.Id, aliasOwner.Id);
        }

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
    public async Task<IActionResult> LinkCallback([FromRoute] string providerName, [FromServices] LeftForThePlayer left)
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
            _proofs.RecordProof(_currentUser.User.Id, owner.Id);
            left.Leave(_currentUser.User.Id, new SignInMethodConnected("Conflict"));
            return LocalRedirect(
                $"/Account?linkResult=Conflict&linkProvider={providerName}&mergeWith={owner.Id}");
        }

        left.Leave(_currentUser.User.Id, new SignInMethodConnected(result));
        return LocalRedirect(returnUrl ?? $"/Account?linkResult={result}&linkProvider={providerName}");
    }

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
    public async Task<IActionResult> VerifyCallback([FromRoute] string providerName, [FromServices] LeftForThePlayer left)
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
        left.Leave(_currentUser.User.Id, new SignInTriedAsProof(providerName));

        return LocalRedirect(string.IsNullOrWhiteSpace(returnUrl) ? "/Account" : returnUrl);
    }

    [HttpPost("Token")]
    public async Task<IActionResult> SignInWithToken([FromHeader(Name = "Authorization")] string? authorization)
    {
        var credential = ApiCredential.Parse(authorization);
        if (credential is not { Failure: null, Kind: ApiCredentialKind.Basic } ||
            !Guid.TryParse(credential.Secret, out var token)) return NotFound();

        var user = await _mediator.Send(new GetUserWhoSignsInWithTokenQuery(token), HttpContext.RequestAborted);
        if (user == null) return NotFound();

        await _currentUser.SetCurrentUser(user);
        return NoContent();
    }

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
        var landing = await DevLandingPage();
        return LocalRedirect(landing == "/" ? SetupUrl("Dev") : landing);
    }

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
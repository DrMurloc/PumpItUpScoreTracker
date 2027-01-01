using System.Security.Claims;
using System.Text.Encodings.Web;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Web.Accessors;
using ScoreTracker.Web.Middleware;

namespace ScoreTracker.Web.Security;

public sealed class ToolKeyAuthenticationScheme : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string ToolIdClaim = "ScoreTracker.ToolId";

    public const string KeyNameClaim = "ScoreTracker.ToolKeyName";

    public const string PersonalTokenClaim = "ScoreTracker.PersonalToken";

    public const string SchemeName = "ApiV2";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public ToolKeyAuthenticationScheme(IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger, UrlEncoder encoder, ISystemClock clock,
        IHttpContextAccessor httpContextAccessor) : base(options, logger, encoder, clock)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var context = _httpContextAccessor.HttpContext;
        if (context == null) return AuthenticateResult.Fail("Not in an HTTP context");

        if (!context.Request.Headers.TryGetValue("Authorization", out var headers) || headers.Count != 1)
            return AuthenticateResult.Fail("Exactly one Authorization header is required");

        var credential = ApiCredential.Parse(headers[0]);
        if (credential.Failure is not null) return AuthenticateResult.Fail(credential.Failure);

        var mediator = context.RequestServices.GetRequiredService<IMediator>();

        if (credential.Kind == ApiCredentialKind.Bearer)
        {
            var tool = await mediator.Send(new GetToolByApiKeyQuery(credential.Secret));
            if (tool is null) return AuthenticateResult.Fail("API key is not valid");

            return AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(ToolIdentity(tool)), SchemeName));
        }

        if (!Guid.TryParse(credential.Secret, out var apiToken))
        {
            var toolByBasic = await mediator.Send(new GetToolByApiKeyQuery(credential.Secret));
            if (toolByBasic is null)
                return AuthenticateResult.Fail(
                    "Password must be a personal token (a GUID) or a tool API key");

            return AuthenticateResult.Success(new AuthenticationTicket(
                new ClaimsPrincipal(ToolIdentity(toolByBasic)), SchemeName));
        }

        var user = await mediator.Send(new GetUserByApiTokenQuery(apiToken));
        if (user == null) return AuthenticateResult.Fail("No user has that personal token");

        return AuthenticateResult.Success(new AuthenticationTicket(PersonalIdentity(user), SchemeName));
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        WhyRefused.Say(Context, (await HandleAuthenticateOnceSafeAsync()).Failure?.Message);
        await base.HandleChallengeAsync(properties);
    }

    public static ClaimsPrincipal PersonalIdentity(User user)
    {
        var principal = user.GetClaimsPrincipal();
        ((ClaimsIdentity)principal.Identity!).AddClaim(new Claim(PersonalTokenClaim, "true"));
        return principal;
    }

    private static ClaimsIdentity ToolIdentity(ToolKeyPrincipal tool)
    {
        return new ClaimsIdentity(new[]
        {
            new Claim(ToolIdClaim, tool.ToolId.ToString()),
            new Claim(KeyNameClaim, tool.KeyName),
            new Claim(ClaimTypes.Name, tool.ToolId.ToString())
        }, SchemeName);
    }
}

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace ScoreTracker.Web.Security;

public sealed class ApiV2Attribute : AuthorizeAttribute
{
    public ApiV2Attribute()
    {
        Policy = nameof(ApiV2Attribute);
        AuthenticationSchemes = ToolKeyAuthenticationScheme.SchemeName;
    }

    public static Task<bool> AuthPolicy(AuthorizationHandlerContext ctx)
    {
        return Task.FromResult(ctx.User.Identity?.IsAuthenticated == true);
    }
}

public static class ApiV2Caller
{
    public static Guid? ToolId(this ClaimsPrincipal principal)
    {
        var claim = principal.FindFirstValue(ToolKeyAuthenticationScheme.ToolIdClaim);
        return Guid.TryParse(claim, out var id) ? id : null;
    }
}

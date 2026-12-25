using System.Security.Claims;

namespace ScoreTracker.Web.Security;

public sealed record EndedSignIn(ClaimsPrincipal Principal);

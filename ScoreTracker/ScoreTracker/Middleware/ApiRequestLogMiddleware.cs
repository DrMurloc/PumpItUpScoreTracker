using System.Diagnostics;
using System.Security.Claims;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.Web.Security;

namespace ScoreTracker.Web.Middleware;

public sealed partial class ApiRequestLogMiddleware
{
    public const int ClientClosedRequest = 499;

    private static readonly PathString ApiPrefix = new("/api");

    private readonly ILogger<ApiRequestLogMiddleware> _logger;
    private readonly RequestDelegate _next;

    public ApiRequestLogMiddleware(RequestDelegate next, ILogger<ApiRequestLogMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments(ApiPrefix))
        {
            await _next(context);
            return;
        }

        var started = Stopwatch.GetTimestamp();
        try
        {
            await _next(context);
        }
        catch
        {
            var status = context.RequestAborted.IsCancellationRequested
                ? ClientClosedRequest
                : StatusCodes.Status500InternalServerError;
            Log(_logger, context, status, Elapsed(started));
            throw;
        }

        Log(_logger, context, context.Response.StatusCode, Elapsed(started));
    }

    public static void LogRejected(ILogger logger, HttpContext context, ApiCredential credential,
        ToolKeyPrincipal? principal)
    {
        var tier = principal is not null ? "tool"
            : credential.Failure is null && Guid.TryParse(credential.Secret, out _) ? "personal"
            : "anonymous";

        ApiRequest(logger, tier, Text(principal?.ToolId), principal?.KeyName ?? string.Empty, string.Empty,
            context.Request.Method, RouteOf(context), WhyRefused.Of(context, StatusCodes.Status429TooManyRequests),
            StatusCodes.Status429TooManyRequests, 0);
    }

    private static void Log(ILogger logger, HttpContext context, int status, long durationMs)
    {
        var user = context.User;
        var toolId = Parse(user.FindFirstValue(ToolKeyAuthenticationScheme.ToolIdClaim));
        var personal = toolId is null && user.HasClaim(c => c.Type == ToolKeyAuthenticationScheme.PersonalTokenClaim);
        var userId = personal ? Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)) : null;
        var tier = toolId is not null ? "tool"
            : personal ? "personal"
            : user.Identity?.IsAuthenticated == true ? "session"
            : "anonymous";

        ApiRequest(logger, tier, Text(toolId),
            toolId is null ? string.Empty : user.FindFirstValue(ToolKeyAuthenticationScheme.KeyNameClaim) ?? string.Empty,
            Text(userId), context.Request.Method, RouteOf(context), WhyRefused.Of(context, status), status, durationMs);
    }

    private static string Text(Guid? id)
    {
        return id?.ToString() ?? string.Empty;
    }

    private static string RouteOf(HttpContext context)
    {
        return (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "(unmatched)";
    }

    private static Guid? Parse(string? claim)
    {
        return Guid.TryParse(claim, out var id) ? id : null;
    }

    private static long Elapsed(long startedTimestamp)
    {
        return (long)Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds;
    }

    [LoggerMessage(EventId = 4200, Level = LogLevel.Information,
        Message = "ApiRequest {Tier} {ToolId} {KeyName} {UserId} {Method} {Route} {Why} {Status} {DurationMs}")]
    private static partial void ApiRequest(ILogger logger, string tier, string toolId, string keyName,
        string userId, string method, string route, string why, int status, long durationMs);
}

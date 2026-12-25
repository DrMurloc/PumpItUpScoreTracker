using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace ScoreTracker.Web.Security;

public sealed class SearchLimit : IRateLimiterPolicy<string>
{
    public const string PolicyName = "Search";

    public const int AsksPerMinute = 120;

    private const string ForwardedFor = "X-Forwarded-For";
    private const int NetworkBytes = 8;

    public Func<OnRejectedContext, CancellationToken, ValueTask> OnRejected { get; } = (context, _) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        return ValueTask.CompletedTask;
    };

    public RateLimitPartition<string> GetPartition(HttpContext httpContext)
    {
        return RateLimitPartition.GetFixedWindowLimiter(WhoAsks(httpContext), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = AsksPerMinute,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    }

    public static string WhoAsks(HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated == true &&
            context.User.FindFirstValue(ClaimTypes.NameIdentifier) is { } account)
            return $"account:{account}";

        var addedByOurProxy = context.Request.Headers[ForwardedFor].ToString().Split(',')[^1].Trim();
        var address = IPEndPoint.TryParse(addedByOurProxy, out var visitor)
            ? visitor.Address
            : context.Connection.RemoteIpAddress;
        return $"address:{NetworkOf(address)}";
    }

    private static string? NetworkOf(IPAddress? address)
    {
        if (address is { IsIPv4MappedToIPv6: true }) address = address.MapToIPv4();
        return address?.AddressFamily == AddressFamily.InterNetworkV6
            ? Convert.ToHexString(address.GetAddressBytes(), 0, NetworkBytes)
            : address?.ToString();
    }
}

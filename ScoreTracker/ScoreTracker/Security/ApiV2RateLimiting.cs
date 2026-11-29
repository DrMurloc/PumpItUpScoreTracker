using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using MediatR;
using Microsoft.AspNetCore.RateLimiting;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.Web.Middleware;

namespace ScoreTracker.Web.Security;

public static class ApiV2RateLimiting
{
    public const string PolicyName = "ApiV2";

    private const int ToolRequestsPerMinute = 600;
    private const int PersonalRequestsPerMinute = 600;

    public static RateLimiterOptions AddApiV2Policy(this RateLimiterOptions options)
    {
        options.AddPolicy(PolicyName, context =>
        {
            var credential = ApiCredential.Parse(context.Request.Headers.Authorization.ToString());
            var isPersonal = credential.Failure is null && Guid.TryParse(credential.Secret, out _);
            var permit = isPersonal ? PersonalRequestsPerMinute : ToolRequestsPerMinute;

            return RateLimitPartition.GetFixedWindowLimiter(PartitionKey(credential), _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
        });

        options.OnRejected = async (context, _) =>
        {
            context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

            if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            {
                var seconds = ((int)retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                context.HttpContext.Response.Headers.RetryAfter = seconds;
                context.HttpContext.Response.Headers["RateLimit-Reset"] = seconds;
            }

            context.HttpContext.Response.Headers["RateLimit-Remaining"] = "0";

            var credential = ApiCredential.Parse(context.HttpContext.Request.Headers.Authorization.ToString());
            var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<ApiRequestLogMiddleware>>();
            ToolKeyPrincipal? principal = null;
            if (credential.Failure is null)
            {
                try
                {
                    var mediator = context.HttpContext.RequestServices.GetRequiredService<IMediator>();
                    principal = await mediator.Send(new RecordRateLimitedRequestCommand(credential.Secret),
                        CancellationToken.None);
                }
                catch (Exception e)
                {
                    logger.LogWarning(e, "A rate-limited request could not be counted");
                }
            }

            ApiRequestLogMiddleware.LogRejected(logger, context.HttpContext, credential, principal);
        };

        return options;
    }

    public static string PartitionKey(ApiCredential credential)
    {
        if (credential.Failure is not null || credential.Secret.Length == 0) return "anonymous";

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(credential.Secret)));
    }
}

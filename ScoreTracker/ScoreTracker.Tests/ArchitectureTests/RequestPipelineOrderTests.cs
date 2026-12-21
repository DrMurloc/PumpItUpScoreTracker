using System;
using System.Linq;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     A refused API call is in the request log too. <c>ApiRequestLogMiddleware</c> sits after authentication, so
///     its line can name the tool that called; after the rate limiter, which logs the calls it turns away itself;
///     and before authorization, which ends a refused call on the spot. Put it after authorization and a call with
///     a bad key leaves no line at all, with every test of the middleware still green.
/// </summary>
public sealed class RequestPipelineOrderTests
{
    private const string Host = "ScoreTracker/ScoreTracker/Program.cs";

    private static readonly string[] Order =
    {
        "app.UseAuthentication();", "app.UseRateLimiter();", "app.UseMiddleware<ApiRequestLogMiddleware>();",
        "app.UseAuthorization();"
    };

    [Fact]
    public void TheApiRequestLogSitsWhereARefusedCallStillReachesIt()
    {
        var host = SourceTree.ReadAllText(Host);
        var places = Order.Select(step => host.IndexOf(step, StringComparison.Ordinal)).ToArray();

        Assert.True(places.All(p => p >= 0) && places.SequenceEqual(places.OrderBy(p => p)),
            $"{Host} must run these in this order:\n{string.Join("\n", Order)}");
    }
}

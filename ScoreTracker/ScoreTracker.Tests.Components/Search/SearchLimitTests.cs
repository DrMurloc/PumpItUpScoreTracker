using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using ScoreTracker.Web.Security;
using Xunit;

namespace ScoreTracker.Tests.Components.Search;

public sealed class SearchLimitTests
{
    private static string WhoAsks(string? forwardedFor, string? connection = "10.0.0.1", string? account = null)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = connection == null ? null : IPAddress.Parse(connection);
        if (forwardedFor != null) context.Request.Headers["X-Forwarded-For"] = forwardedFor;
        if (account != null)
            context.User = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, account) }, "Test"));
        return SearchLimit.WhoAsks(context);
    }

    [Theory]
    [InlineData("203.0.113.7:51234", "203.0.113.7")]
    [InlineData("203.0.113.7", "203.0.113.7:50000")]
    [InlineData("[2001:db8:1:2::9]:51234", "2001:db8:1:2:ffff::1")]
    public void OneVisitorIsOneBucketWhateverThePort(string first, string second)
    {
        Assert.Equal(WhoAsks(first), WhoAsks(second));
        Assert.NotEqual(WhoAsks(first), WhoAsks("198.51.100.4:51234"));
        Assert.NotEqual(WhoAsks(first), WhoAsks("[2001:db8:1:3::9]:51234"));
    }

    [Fact]
    public void AnAddressTheVisitorMadeUpDoesNotCount()
    {
        Assert.Equal(WhoAsks("203.0.113.7:51234"), WhoAsks("198.51.100.4, 198.51.100.5:80,203.0.113.7:51234"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("unknown")]
    public void WithoutAProxyTheConnectionSaysWhoItIs(string? forwardedFor)
    {
        Assert.Equal(WhoAsks("203.0.113.7:1"), WhoAsks(forwardedFor, "203.0.113.7"));
        Assert.Equal(WhoAsks("203.0.113.7:1"), WhoAsks(forwardedFor, "::ffff:203.0.113.7"));
        Assert.NotNull(WhoAsks(forwardedFor, null));
    }

    [Fact]
    public void AnAccountIsOneBucketWhereverItAsksFrom()
    {
        Assert.Equal(WhoAsks("203.0.113.7:1", account: "one"), WhoAsks("198.51.100.4:1", account: "one"));
        Assert.NotEqual(WhoAsks("203.0.113.7:1", account: "one"), WhoAsks("203.0.113.7:1", account: "two"));
        Assert.NotEqual(WhoAsks("203.0.113.7:1", account: "one"), WhoAsks("203.0.113.7:1"));
    }
}

using ScoreTracker.ChartComments.Domain;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class LinkTrustTests
{
    private static bool Trusted(string url, params string[] toolHosts)
    {
        var uri = LinkTrust.TryParse(url);
        Assert.NotNull(uri);

        return new LinkTrust(toolHosts).IsTrusted(uri!);
    }

    [Theory]
    [InlineData("https://youtu.be/kQw8ZmVn4rE")]
    [InlineData("https://www.youtube.com/watch?v=abc")]
    [InlineData("http://reddit.com/r/piu")]
    [InlineData("https://piucenter.com/chart/baroque-virus-s20")]
    [InlineData("https://piuscores.arroweclip.se/Charts")]
    [InlineData("https://pumpout2020.anyhowstep.com/")]
    [Trait("Verifies", "CLINK-004")]
    public void KnownDomainsAndTheirSubdomainsAreTrusted(string url)
    {
        Assert.True(Trusted(url));
    }

    [Theory]
    [InlineData("https://youtube.com.evil.tld/watch")]
    [InlineData("https://notyoutube.com/watch")]
    [InlineData("https://evilyoutu.be/abc")]
    [InlineData("https://anyhowstep.com/")]
    [InlineData("https://stepcharts.example.net/pattern/2201")]
    [Trait("Verifies", "CLINK-004")]
    public void LookalikeHostsAreNotTrusted(string url)
    {
        Assert.False(Trusted(url));
    }

    [Fact]
    [Trait("Verifies", "CLINK-004")]
    public void APublicToolIsTrustedOnItsExactHostOnly()
    {
        Assert.True(Trusted("https://tools.example.com/piu", "tools.example.com"));
        Assert.False(Trusted("https://evil.example.com/piu", "tools.example.com"));
        Assert.False(Trusted("https://example.com/piu", "tools.example.com"));
    }

    [Fact]
    [Trait("Verifies", "CLINK-004")]
    public void ATrailingDotDoesNotDodgeTheComparison()
    {
        Assert.True(Trusted("https://youtu.be./abc"));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html;base64,PHNjcmlwdD4=")]
    [InlineData("file:///etc/passwd")]
    [InlineData("/relative/path")]
    [InlineData("not a url at all")]
    [Trait("Verifies", "CLINK-002")]
    public void OnlyAbsoluteHttpAndHttpsParse(string candidate)
    {
        Assert.Null(LinkTrust.TryParse(candidate));
    }
}

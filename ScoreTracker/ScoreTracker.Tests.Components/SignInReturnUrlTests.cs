using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class SignInReturnUrlTests
{
    [Theory]
    [InlineData("/")]
    [InlineData("/CommunityTools")]
    [InlineData("/CommunityTools/Invite/5f0c3c47-7b5e-4a33-9c56-0d1e2f3a4b5c")]
    [InlineData("/Account?tab=signin")]
    [Trait("Verifies", "SIGNIN-008")]
    public void KeepsAPathOnThisSite(string url)
    {
        Assert.Equal(url, SignInReturnUrl.Sanitize(url));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://evil.example/")]
    [InlineData("//evil.example/")]
    [InlineData("/\\evil.example/")]
    [InlineData("javascript:alert(1)")]
    [InlineData("CommunityTools")]
    [InlineData("/Account\n")]
    [Trait("Verifies", "SIGNIN-008")]
    public void RefusesAnythingThatLeavesThisSite(string? url)
    {
        Assert.Null(SignInReturnUrl.Sanitize(url));
    }

    [Theory]
    [InlineData("/Login")]
    [InlineData("/login/Discord")]
    [InlineData("/Welcome")]
    [InlineData("/PiuGameLogin?returnUrl=%2F")]
    [InlineData("/Setup?from=Discord")]
    [Trait("Verifies", "SIGNIN-008")]
    public void RefusesTheSignInPagesAndSetup(string url)
    {
        Assert.Null(SignInReturnUrl.Sanitize(url));
    }

    [Fact]
    [Trait("Verifies", "SIGNIN-008")]
    public void AppendsTheAddressEscapedAndLeavesAPathBareWithoutOne()
    {
        Assert.Equal("/Setup?from=Discord&returnUrl=%2FCommunityTools",
            SignInReturnUrl.Append("/Setup?from=Discord", "/CommunityTools"));
        Assert.Equal("/Login", SignInReturnUrl.Append("/Login", null));
    }
}

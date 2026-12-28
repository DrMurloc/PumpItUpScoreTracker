using System;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Domain;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class WebhookSecretsTests
{
    private const string Secret = "vfy_abc123";
    private static readonly string Hash = WebhookSecrets.HashOf(Secret);

    [Theory]
    [InlineData("vfy_abc123")]
    [InlineData("  vfy_abc123  ")]
    [InlineData("vfy_abc123\n")]
    [InlineData("\"vfy_abc123\"")]
    [InlineData("{\"secret\":\"vfy_abc123\"}")]
    [InlineData("{\"ok\":true,\"challenge\":\"vfy_abc123\"}")]
    [Trait("Verifies", "HOOKS-012")]
    public void TheseAllCountAsAnAnswer(string body)
    {
        Assert.True(WebhookSecrets.Answers(body, Hash));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("OK")]
    [InlineData("vfy_somethingelse")]
    [InlineData("vfy_abc")]
    [Trait("Verifies", "HOOKS-012")]
    public void TheseDoNot(string? body)
    {
        Assert.False(WebhookSecrets.Answers(body, Hash));
    }

    [Theory]
    [InlineData("{\"type\":\"url_verification\"}")]
    [InlineData("url_verification")]
    [InlineData("{\"type\":\"url_verification\",\"challenge\":\"vfy_whatever\"}")]
    [Trait("Verifies", "HOOKS-012")]
    public void EchoingOurOwnRequestBackProvesNothing(string body)
    {
        Assert.False(WebhookSecrets.Answers(body, Hash));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-008")]
    public void AGeneratedSecretIsPrefixedLongAndUnique()
    {
        var first = WebhookVerificationSecret.New();
        var second = WebhookVerificationSecret.New();

        Assert.StartsWith("vfy_", first);
        Assert.NotEqual(first, second);
        Assert.Equal(WebhookVerificationSecret.Prefix.Length + 48, first.Length);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-008")]
    public void SurroundingWhitespaceIsNotPartOfTheSecret()
    {
        Assert.Equal(WebhookSecrets.HashOf(Secret), WebhookSecrets.HashOf("  " + Secret + "  "));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-008")]
    public void TheHashIsNotTheSecret()
    {
        Assert.DoesNotContain(Secret, Hash, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(64, Hash.Length);
    }
}

public sealed class WebhookTargetTests
{
    [Theory]
    [InlineData("https://planner.example/hook", true)]
    [InlineData("http://planner.example/hook", true)]
    [InlineData("ftp://planner.example/hook", false)]
    [InlineData("file:///etc/passwd", false)]
    [Trait("Verifies", "HOOKS-004")]
    public void OnlyHttpSchemesAreUsable(string url, bool expected)
    {
        Assert.Equal(expected, WebhookTarget.HasUsableScheme(new Uri(url)));
    }

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("10.1.2.3")]
    [InlineData("172.16.0.1")]
    [InlineData("172.31.255.254")]
    [InlineData("192.168.1.1")]
    [InlineData("169.254.169.254")]
    [InlineData("::1")]
    [InlineData("fd00::1")]
    [InlineData("100.64.0.1")]
    [InlineData("100.127.255.254")]
    [InlineData("168.63.129.16")]
    [InlineData("224.0.0.1")]
    [InlineData("255.255.255.255")]
    [InlineData("0.0.0.0")]
    [InlineData("::")]
    [InlineData("ff02::1")]
    [InlineData("::ffff:10.1.2.3")]
    [Trait("Verifies", "HOOKS-005")]
    public void PrivateAddressesAreRefused(string address)
    {
        Assert.True(WebhookTarget.IsPrivate(System.Net.IPAddress.Parse(address)));
    }

    [Theory]
    [InlineData("8.8.8.8")]
    [InlineData("172.15.0.1")]
    [InlineData("172.32.0.1")]
    [InlineData("192.169.0.1")]
    [InlineData("100.63.255.255")]
    [InlineData("100.128.0.1")]
    [InlineData("168.63.129.17")]
    [InlineData("223.255.255.254")]
    [InlineData("2001:4860:4860::8888")]
    [Trait("Verifies", "HOOKS-005")]
    public void PublicAddressesAreFine(string address)
    {
        Assert.False(WebhookTarget.IsPrivate(System.Net.IPAddress.Parse(address)));
    }

    [Theory]
    [InlineData("http://localhost:5000/hook")]
    [InlineData("http://api.localhost/hook")]
    [InlineData("http://box.local/hook")]
    [InlineData("http://svc.internal/hook")]
    [Trait("Verifies", "HOOKS-005")]
    public void PrivateSoundingNamesAreRefusedWithoutResolving(string url)
    {
        Assert.True(WebhookTarget.HasPrivateHostname(new Uri(url)));
    }

    [Fact]
    public void AnOrdinaryHostnameIsNotRefusedByName()
    {
        Assert.False(WebhookTarget.HasPrivateHostname(new Uri("https://planner.example/hook")));
    }
}

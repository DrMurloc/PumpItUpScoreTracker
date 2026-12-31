using Microsoft.Extensions.Options;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.CommunityTools.Infrastructure;
using ScoreTracker.CommunityTools.Wiring;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace ScoreTracker.Tests.Integration;

[ExcludeFromCodeCoverage]
public sealed class WebhookConnectionsTests : IDisposable
{
    private readonly WireMockServer _maker = WireMockServer.Start();

    public void Dispose()
    {
        _maker.Stop();
    }

    private static WebhookDeliveryClient Build(bool allowsPrivate)
    {
        var configuration = Options.Create(new CommunityToolsConfiguration { AllowPrivateWebhookTargets = allowsPrivate });
        return new WebhookDeliveryClient(WebhookConnections.Client(configuration), configuration);
    }

    private async Task WakeTheMakerAsync()
    {
        using var patient = new HttpClient();
        using var _ = await patient.PostAsync($"{_maker.Url}/piu", new StringContent("{}"));
        _maker.ResetLogEntries();
    }

    private static Task<WebhookDeliveryOutcome> Deliver(WebhookDeliveryClient client, string url) => client.Post(new Uri(url), "{}", "d-1", null, null, CancellationToken.None);

    [Theory]
    [Trait("Verifies", "DELIVERY-016")]
    [InlineData("localhost")]
    [InlineData("127.0.0.1")]
    [InlineData("[::1]")]
    [InlineData("0.0.0.0")]
    public async Task WhatLeadsToAPrivateAddressIsRefusedAndNeverTriedAgain(string host)
    {
        var client = Build(allowsPrivate: false);
        var url = $"http://{host}:{_maker.Ports[0]}/piu";

        var delivered = await Deliver(client, url);
        var verified = await client.Verify(new Uri(url), WebhookSecrets.HashOf("made-up"), null, null, CancellationToken.None);

        Assert.Equal((WebhookFailureReason.RefusedTarget, false), (delivered.Reason, delivered.Retryable));
        Assert.Equal(WebhookFailureReason.RefusedTarget, verified.Reason);
        Assert.Empty(_maker.LogEntries);
    }

    [Fact]
    [Trait("Verifies", "DELIVERY-016")]
    public async Task WhereTheyAreAllowedItIsDelivered()
    {
        _maker.Given(Request.Create().WithPath("/piu").UsingPost()).RespondWith(Response.Create().WithStatusCode(200));
        await WakeTheMakerAsync();

        var outcome = await Deliver(Build(allowsPrivate: true), $"http://localhost:{_maker.Ports[0]}/piu");

        Assert.Equal((true, WebhookFailureReason.None), (outcome.Succeeded, outcome.Reason));
        Assert.Single(_maker.LogEntries);
    }

    [Fact]
    [Trait("Verifies", "DELIVERY-008")]
    public async Task AHostThatIsNowhereIsStillADnsFailure()
    {
        var outcome = await Deliver(Build(allowsPrivate: false), "https://this-host-does-not-exist.piuscores-test.invalid/piu");

        Assert.Equal(WebhookFailureReason.DnsFailure, outcome.Reason);
    }
}

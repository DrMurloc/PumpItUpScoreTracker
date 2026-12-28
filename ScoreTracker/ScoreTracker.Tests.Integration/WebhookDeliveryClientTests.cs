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
public sealed class WebhookDeliveryClientTests : IDisposable
{
    private readonly WireMockServer _maker = WireMockServer.Start();

    public void Dispose()
    {
        _maker.Stop();
    }

    private static WebhookDeliveryClient Build()
    {
        var configuration = Options.Create(new CommunityToolsConfiguration { AllowPrivateWebhookTargets = true });
        return new WebhookDeliveryClient(WebhookConnections.Client(configuration), configuration);
    }

    private const string Secret = "vfy_abc123";

    private static readonly string SecretHash = WebhookSecrets.HashOf(Secret);

    private Uri Hook(string path)
    {
        return new Uri($"{_maker.Urls[0].TrimEnd('/')}/{path}");
    }

    [Fact]
    [Trait("Verifies", "DELIVERY-009")]
    public async Task ALocalRunStillDeliversToTheLoopbackMakerWhenPublicTargetsAreRefused()
    {
        _maker.Given(Request.Create().WithPath("/local").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200));
        var local = new WebhookDeliveryClient(new HttpClient(),
            Options.Create(new CommunityToolsConfiguration { AllowPublicWebhookTargets = false }));

        var delivered = await local.Post(Hook("local"), "{}", "d-1", null, null, CancellationToken.None);
        var refused = await local.Post(new Uri("https://tool.example/hooks"), "{}", "d-2", null, null,
            CancellationToken.None);

        Assert.True(delivered.Succeeded);
        Assert.Equal(WebhookFailureReason.RefusedTarget, refused.Reason);
        Assert.Single(_maker.LogEntries);
    }

    [Fact]
    [Trait("Verifies", "DELIVERY-002")]
    public async Task ASuccessCarriesTheStatusCodeAndTheHeadersArriveOnTheWire()
    {
        _maker.Given(Request.Create().WithPath("/hook").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(202));

        var outcome = await Build().Post(Hook("hook"), "{\"a\":1}", "d-123",
            "X-Planner-Token", "s3cret", CancellationToken.None);

        Assert.True(outcome.Succeeded);
        Assert.Equal(202, outcome.StatusCode);

        var sent = _maker.LogEntries.Single().RequestMessage;
        Assert.Equal("d-123", sent.Headers![WebhookHeaders.DeliveryId].Single());
        Assert.Equal("s3cret", sent.Headers["X-Planner-Token"].Single());
        Assert.Equal("{\"a\":1}", sent.Body);
    }

    [Fact]
    [Trait("Verifies", "DELIVERY-002")]
    public async Task NoConfiguredHeaderSendsNoExtraHeader()
    {
        _maker.Given(Request.Create().WithPath("/hook").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200));

        var outcome = await Build().Post(Hook("hook"), "{}", "d-1", null, null, CancellationToken.None);

        Assert.True(outcome.Succeeded);
    }

    [Theory]
    [InlineData(400, WebhookFailureReason.ClientError)]
    [InlineData(401, WebhookFailureReason.ClientError)]
    [InlineData(404, WebhookFailureReason.ClientError)]
    [InlineData(500, WebhookFailureReason.ServerError)]
    [InlineData(502, WebhookFailureReason.ServerError)]
    [Trait("Verifies", "DELIVERY-008")]
    public async Task TheStatusCodeDecidesWhoseFaultItWas(int status, WebhookFailureReason expected)
    {
        _maker.Given(Request.Create().WithPath("/hook").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(status).WithBody("nope"));

        var outcome = await Build().Post(Hook("hook"), "{}", "d-1", null, null, CancellationToken.None);

        Assert.False(outcome.Succeeded);
        Assert.Equal(expected, outcome.Reason);
        Assert.Equal(status, outcome.StatusCode);
        Assert.Equal("nope", outcome.RemoteBodySnippet);
    }

    [Fact]
    public async Task AHugeErrorBodyIsTruncated()
    {
        _maker.Given(Request.Create().WithPath("/hook").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(500).WithBody(new string('x', 5000)));

        var outcome = await Build().Post(Hook("hook"), "{}", "d-1", null, null, CancellationToken.None);

        Assert.Equal(500, outcome.RemoteBodySnippet!.Length);
    }

    [Fact]
    [Trait("Verifies", "DELIVERY-008")]
    public async Task AHangingEndpointIsATimeoutNotAnUnclassifiedFailure()
    {
        _maker.Given(Request.Create().WithPath("/hook").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200).WithDelay(TimeSpan.FromSeconds(15)));

        var outcome = await Build().Post(Hook("hook"), "{}", "d-1", null, null, CancellationToken.None);

        Assert.False(outcome.Succeeded);
        Assert.Equal(WebhookFailureReason.Timeout, outcome.Reason);
        Assert.Null(outcome.StatusCode);
    }

    [Fact]
    [Trait("Verifies", "DELIVERY-008")]
    public async Task AHostThatDoesNotResolveIsADnsFailure()
    {
        var outcome = await Build().Post(
            new Uri("https://this-host-does-not-exist.piuscores-test.invalid/hook"), "{}", "d-1",
            null, null, CancellationToken.None);

        Assert.False(outcome.Succeeded);
        Assert.Equal(WebhookFailureReason.DnsFailure, outcome.Reason);
    }

    [Fact]
    [Trait("Verifies", "DELIVERY-008")]
    public async Task TheCallersCancellationIsNotReportedAsATimeout()
    {
        _maker.Given(Request.Create().WithPath("/hook").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200).WithDelay(TimeSpan.FromSeconds(15)));
        using var cancelled = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Build().Post(Hook("hook"), "{}", "d-1", null, null, cancelled.Token));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-012")]
    public async Task AnEndpointThatAnswersWithTheSecretVerifies()
    {
        _maker.Given(Request.Create().WithPath("/verify").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200).WithBody(Secret));

        var outcome = await Build().Verify(Hook("verify"), SecretHash, null, null,
            CancellationToken.None);

        Assert.True(outcome.Succeeded);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-012")]
    public async Task A200WithoutTheSecretIsAnInvalidResponseWithTheBody()
    {
        _maker.Given(Request.Create().WithPath("/verify").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200).WithBody("Hello from nginx"));

        var outcome = await Build().Verify(Hook("verify"), SecretHash, null, null,
            CancellationToken.None);

        Assert.False(outcome.Succeeded);
        Assert.Equal(WebhookFailureReason.InvalidResponse, outcome.Reason);
        Assert.Equal("Hello from nginx", outcome.RemoteBodySnippet);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-007")]
    public async Task VerificationCarriesTheOutboundHeader()
    {
        _maker.Given(Request.Create().WithPath("/verify").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200).WithBody(Secret));

        await Build().Verify(Hook("verify"), SecretHash, "X-Planner-Token", "s3cret",
            CancellationToken.None);

        Assert.Equal("s3cret",
            _maker.LogEntries.Single().RequestMessage.Headers!["X-Planner-Token"].Single());
    }

    [Fact]
    [Trait("Verifies", "HOOKS-012")]
    public async Task AVerificationAgainstADeadHostFailsWithoutThrowing()
    {
        var outcome = await Build().Verify(
            new Uri("https://this-host-does-not-exist.piuscores-test.invalid/verify"), SecretHash,
            null, null, CancellationToken.None);

        Assert.False(outcome.Succeeded);
        Assert.Equal(WebhookFailureReason.DnsFailure, outcome.Reason);
    }
}

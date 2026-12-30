using System.Security.Cryptography;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.Data.Clients;
using ScoreTracker.Data.Configuration;
using ScoreTracker.CommunityTools.Application;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.CommunityTools.Infrastructure;
using ScoreTracker.CommunityTools.Wiring;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class WebhookDeliveryChainTests : IAsyncLifetime, IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 8, 2, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid ToolId = Guid.Parse("aaaaaaaa-0000-0000-0000-00000000000a");
    private static readonly Guid PlayerId = Guid.Parse("bbbbbbbb-0000-0000-0000-00000000000b");

    private readonly SqlServerFixture _fixture;
    private readonly WireMockServer _maker = WireMockServer.Start();

    public WebhookDeliveryChainTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync()
    {
        return _fixture.ResetAsync();
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _maker.Stop();
    }

    private Uri Hook => new($"{_maker.Urls[0].TrimEnd('/')}/hook");

    private EFToolRepository Tools => new(_fixture.DbContextFactory);

    private EFWebhookDeliveryRepository Deliveries => new(_fixture.DbContextFactory);

    private readonly ToolSecretProtector _protector = new(new KeyEnvelope(
        Options.Create(new KeyVaultConfiguration
        {
            LocalKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
        })));

    private EFToolSecretReader Secrets => new(_fixture.DbContextFactory, _protector);

    private WebhookDeliveryDispatcher Dispatcher()
    {
        return new WebhookDeliveryDispatcher(Deliveries, new WebhookDeliveryClient(new HttpClient(), Options.Create(new CommunityToolsConfiguration())),
            Tools, Secrets,
            Mock.Of<IDateTimeOffsetAccessor>(d => d.Now == Now));
    }

    private async Task<Tool> GivenAConnectedTool()
    {
        var tool = Tool.Create(ToolId, Guid.NewGuid(), Name.From("Planner"), Now);
        tool.SetWebhook(WebhookMode.ScorePush, Hook, 0, hasOutboundHeader: true);
        tool.MarkWebhookVerified(Now);
        await Tools.Save(tool);
        await Secrets
            .SetOutboundHeader(ToolId, "X-Planner-Token", "s3cret");
        return tool;
    }

    private static DeliveryPayload.PlayerBlock Player()
    {
        return new DeliveryPayload.PlayerBlock("Phoenix", "phoenix", PlayerId, "DrMurloc", "MURLOC#1");
    }

    private static DeliveryPayload.Change[] OneChange()
    {
        return new[]
        {
            new DeliveryPayload.Change(Guid.Parse("cccccccc-0000-0000-0000-00000000000c"),
                false, 990_000, 999_231, null, null, "PerfectGame", false)
        };
    }

    [Theory]
    [Trait("Verifies", "DELIVERY-002")]
    [Trait("Verifies", "HOOKS-015")]
    [InlineData(false, "\"test\":false")]
    [InlineData(true, "\"test\":true")]
    public async Task ADeliveryReachesTheMakerAndSaysWhetherItIsATestAndTheQueueRecordsIt(bool isTest, string says)
    {
        _maker.Given(Request.Create().WithPath("/hook").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200));
        var tool = await GivenAConnectedTool();

        await Dispatcher().Dispatch(tool, Player(), null, OneChange(), false, isTest,
            CancellationToken.None);

        var sent = _maker.LogEntries.Single().RequestMessage;
        Assert.Equal("s3cret", sent.Headers!["X-Planner-Token"].Single());
        Assert.Contains(says, sent.Body);
        Assert.Contains("MURLOC#1", sent.Body);
        Assert.Contains("999231", sent.Body);

        var row = (await Deliveries.GetForTool(ToolId, 10)).Single();
        Assert.Equal(DeliveryStatus.Succeeded, row.Status);
        Assert.Equal(200, row.RemoteStatusCode);
    }

    [Fact]
    [Trait("Verifies", "DELIVERY-008")]
    [Trait("Verifies", "DELIVERY-013")]
    public async Task AFailedDeliveryIsQueuedWithItsBodyAndAnAttemptTime()
    {
        _maker.Given(Request.Create().WithPath("/hook").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(500).WithBody("boom"));
        var tool = await GivenAConnectedTool();

        await Dispatcher().Dispatch(tool, Player(), null, OneChange(), false, false,
            CancellationToken.None);

        var row = (await Deliveries.GetForTool(ToolId, 10)).Single();
        Assert.Equal(DeliveryStatus.Failed, row.Status);
        Assert.Equal(WebhookFailureReason.ServerError, row.FailureReason);
        Assert.Equal("boom", row.RemoteBodySnippet);
        Assert.NotNull(row.NextAttemptAt);
        Assert.NotNull(row.Body);
    }

    [Fact]
    [Trait("Verifies", "DELIVERY-010")]
    public async Task TheRetrySweepReDeliversWhatFailed()
    {
        _maker.Given(Request.Create().WithPath("/hook").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(503));
        var tool = await GivenAConnectedTool();
        await Dispatcher().Dispatch(tool, Player(), null, OneChange(), false, false,
            CancellationToken.None);

        _maker.Reset();
        _maker.Given(Request.Create().WithPath("/hook").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200));

        var due = await Deliveries.GetDue(Now.AddHours(1), 50, Now.AddHours(2));
        var delivery = Assert.Single(due);
        Assert.True(await Dispatcher().Attempt(delivery.Id, CancellationToken.None));

        var row = (await Deliveries.GetForTool(ToolId, 10)).Single();
        Assert.Equal(DeliveryStatus.Succeeded, row.Status);
        Assert.Equal(2, row.Attempt);
    }

    [Fact]
    [Trait("Verifies", "DELIVERY-012")]
    public async Task ARetryStopsIfTheUrlChangedAndWasNotReVerified()
    {
        _maker.Given(Request.Create().WithPath("/hook").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(500));
        var tool = await GivenAConnectedTool();
        await Dispatcher().Dispatch(tool, Player(), null, OneChange(), false, false,
            CancellationToken.None);

        tool.SetWebhook(WebhookMode.ScorePush, new Uri("https://elsewhere.example/hook"), 0,
            hasOutboundHeader: true);
        await Tools.Save(tool);

        var delivery = Assert.Single(await Deliveries.GetDue(Now.AddHours(1), 50, Now.AddHours(2)));
        Assert.False(await Dispatcher().Attempt(delivery.Id, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "DELIVERY-013")]
    [Trait("Verifies", "PGSESS-001")]
    [Trait("Verifies", "PGSESS-008")]
    public async Task ASessionDeliveryIsSentAndNeverWrittenDown()
    {
        _maker.Given(Request.Create().WithPath("/hook").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200));

        var tool = Tool.Create(ToolId, Guid.NewGuid(), Name.From("Tracker"), Now);
        tool.SetWebhook(WebhookMode.PiuGameSession, Hook, 0, hasOutboundHeader: true);
        tool.MarkWebhookVerified(Now);
        await Tools.Save(tool);
        await Tools.GrantShare(ToolId, PlayerId, ShareSource.Direct, Now);

        var client = new SessionDeliveryClient(Tools, new WebhookDeliveryClient(new HttpClient(), Options.Create(new CommunityToolsConfiguration())),
            Secrets,
            new EFToolActivityRepository(_fixture.DbContextFactory),
            new EFToolMakerBanRepository(_fixture.DbContextFactory),
            Mock.Of<IDateTimeOffsetAccessor>(d => d.Now == Now),
            NullLogger<SessionDeliveryClient>.Instance);

        await client.DeliverSession(PlayerId, MixEnum.Phoenix, RedactedString.From("sid-live-abc"),
            "MURLOC#1");

        Assert.Contains("sid-live-abc", _maker.LogEntries.Single().RequestMessage.Body);
        Assert.Empty(await Deliveries.GetForTool(ToolId, 10));
    }

    [Fact]
    [Trait("Verifies", "DELIVERY-011")]
    public async Task ASecondSweepFindsNothingWhileTheFirstStillHoldsTheRows()
    {
        _maker.Given(Request.Create().WithPath("/hook").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(500));
        var tool = await GivenAConnectedTool();
        await Dispatcher().Dispatch(tool, Player(), null, OneChange(), false, false,
            CancellationToken.None);

        var first = await Deliveries.GetDue(Now.AddHours(1), 50, Now.AddHours(2));
        Assert.Single(first);

        var second = await Deliveries.GetDue(Now.AddHours(1), 50, Now.AddHours(2));
        Assert.Empty(second);
    }
}

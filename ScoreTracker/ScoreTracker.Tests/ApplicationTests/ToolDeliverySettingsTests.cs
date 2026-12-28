using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.CommunityTools.Application;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.CommunityTools.Infrastructure;
using ScoreTracker.CommunityTools.Wiring;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ToolDeliverySettingsTests
{
    private const string PrivateNetwork = "That address is on a private network, so we won't deliver to it — from our servers it would point at our own infrastructure rather than yours. Use a public hostname, or run PIU Scores locally to develop against localhost.";

    private static readonly DateTimeOffset Now = new(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid ToolId = Guid.Parse("3b8f2c61-90d7-4e5a-a1c4-7f6e0d2b9851");
    private static readonly Guid MakerId = Guid.Parse("9e4d1a70-5c3b-4f82-b6e9-0a7c8d5f2b16");
    private static readonly Guid AdminId = Guid.Parse("E38954C4-B1B1-418A-93F6-C4B25C98B713");
    private static readonly Uri Hook = new("https://203.0.113.7/piu");

    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IWebhookDeliveryClient> _makersServer = new();
    private readonly Mock<IWebhookDeliveryDispatcher> _dispatcher = new();
    private readonly Mock<IToolSecretReader> _secrets = new();
    private readonly Mock<IToolRepository> _tools = new();
    private readonly Mock<IUserReader> _users = new();
    private readonly Tool _tool = Tool.Create(ToolId, MakerId, Name.From("Planner"), Now);

    public ToolDeliverySettingsTests()
    {
        SignedInAs(MakerId);
        _tools.Setup(t => t.GetTool(ToolId, It.IsAny<CancellationToken>())).ReturnsAsync(_tool);
        _tools.Setup(t => t.GetReadablePlayerIds(It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Guid>());
        _users.Setup(u => u.GetExternalLogins(It.IsAny<IEnumerable<Guid>>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, string>());
        _users.Setup(u => u.GetUser(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _currentUser.Object.User);
        _secrets.Setup(s => s.GetVerificationSecretHash(ToolId, It.IsAny<CancellationToken>())).ReturnsAsync(WebhookSecrets.HashOf("a made-up answer"));
        _makersServer.Setup(c => c.Verify(It.IsAny<Uri>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>())).ReturnsAsync(WebhookVerificationOutcome.Verified());
        _tools.Setup(t => t.SaveVerification(It.IsAny<Tool>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _tool.SetWebhook(WebhookMode.ScorePush, Hook, 0, hasOutboundHeader: true);
        _tool.MarkWebhookVerified(Now);
    }

    private void SignedInAs(Guid id) =>
        _currentUser.SetupGet(c => c.User).Returns(new User(id, Name.From("NIGHTJAR"), true, null, new Uri("https://example.invalid/a.png"), null));

    private ToolManagementSaga Settings() => new(_tools.Object, _users.Object, _currentUser.Object, FakeDateTime.At(Now).Object, Mock.Of<IMediator>(), _secrets.Object, _makersServer.Object,
        Options.Create(new CommunityToolsConfiguration()), Mock.Of<IToolMakerBanRepository>(), new ToolReach(_tools.Object, _users.Object),
        new DiscordNames(Mock.Of<IBotClient>(), new MemoryCache(new MemoryCacheOptions()), NullLogger<DiscordNames>.Instance));

    private ToolDebugSaga Tests() => new(_tools.Object, _dispatcher.Object, Mock.Of<IWebhookDeliveryRepository>(), _users.Object, Mock.Of<IScoreReader>(), _currentUser.Object);

    private Task ChangeAsync(string setting) => setting switch
    {
        "header" => Settings().Handle(new SetToolOutboundHeaderCommand(ToolId, "a made-up value"), CancellationToken.None),
        "secret" => Settings().Handle(new SetToolVerificationSecretCommand(ToolId, "a made-up answer"), CancellationToken.None),
        "address" => MoveToAsync("https://203.0.113.8/piu"),
        _ => Settings().Handle(new VerifyToolWebhookCommand(ToolId), CancellationToken.None)
    };

    private Task MoveToAsync(string address) => Settings().Handle(new SetToolWebhookCommand(ToolId, WebhookMode.ScorePush, address, [MixEnum.Phoenix2]), CancellationToken.None);

    private Task SendATestAsync() => Tests().Handle(new SendTestDeliveryCommand(ToolId, MixEnum.Phoenix2, UseMyLastImport: false), CancellationToken.None);

    private void VerifyTests(Func<Times> sent) => _dispatcher.Verify(d => d.Dispatch(It.IsAny<Tool>(), It.IsAny<DeliveryPayload.PlayerBlock>(), It.IsAny<Guid?>(), It.IsAny<IReadOnlyList<DeliveryPayload.Change>>(),
        It.IsAny<bool>(), true, It.IsAny<CancellationToken>()), sent);

    [Theory]
    [Trait("Verifies", "HOOKS-001")]
    [InlineData("header")]
    [InlineData("secret")]
    [InlineData("address")]
    [InlineData("verify")]
    public async Task TheMakerAndTheMaintainerChangeTheSettingsAndNobodyElse(string setting)
    {
        await ChangeAsync(setting);
        SignedInAs(AdminId);
        await ChangeAsync(setting);
        _tools.Invocations.Clear();
        _secrets.Invocations.Clear();

        SignedInAs(Guid.NewGuid());
        var refused = await Assert.ThrowsAsync<ToolNotFoundException>(() => ChangeAsync(setting));

        Assert.Equal("That tool doesn't exist, or isn't yours.", refused.Message);
        _tools.Verify(t => t.Save(It.IsAny<Tool>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Empty(_secrets.Invocations);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-001")]
    [Trait("Verifies", "HOOKS-015")]
    public async Task OnlyTheMakerSendsATest()
    {
        await SendATestAsync();
        VerifyTests(Times.Once);

        foreach (var somebodyElse in new[] { AdminId, Guid.NewGuid() })
        {
            SignedInAs(somebodyElse);
            await Assert.ThrowsAsync<ToolNotFoundException>(SendATestAsync);
        }

        VerifyTests(Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DELIVERY-006")]
    public async Task ASessionToolIsRefusedATest()
    {
        _tool.SetWebhook(WebhookMode.PiuGameSession, Hook, 0, hasOutboundHeader: true);

        var refused = await Assert.ThrowsAsync<ToolWebhookModeException>(SendATestAsync);

        Assert.Equal("A test delivery needs a webhook mode that carries a body. Session mode has none — we never write that body down, so there is nothing to send you out of band.", refused.Message);
        VerifyTests(Times.Never);
    }

    [Theory]
    [Trait("Verifies", "HOOKS-005")]
    [InlineData("http://localhost:8787/piu")]
    [InlineData("https://192.168.1.20/piu")]
    public async Task APrivateAddressIsRefusedByATypeOfItsOwnInTheWordsOfBefore(string address)
    {
        var refused = await Assert.ThrowsAsync<PrivateWebhookAddressException>(() => MoveToAsync(address));

        Assert.Equal(PrivateNetwork, refused.Message);
        Assert.Equal(Hook, _tool.WebhookUrl);
        _tool.SetWebhook(WebhookMode.ScorePush, new Uri(address), 0, hasOutboundHeader: true);
        await Assert.ThrowsAsync<PrivateWebhookAddressException>(() => ChangeAsync("verify"));
        _makersServer.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "HOOKS-012")]
    public async Task APassSavesThatTheServerIsVerifiedAndNothingElse()
    {
        await ChangeAsync("verify");

        _tools.Verify(t => t.SaveVerification(_tool, WebhookSecrets.HashOf("a made-up answer"), It.IsAny<CancellationToken>()), Times.Once);
        _tools.Verify(t => t.Save(It.IsAny<Tool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [Trait("Verifies", "HOOKS-012")]
    [InlineData(false, "The address or the secret changed while your server was answering. Verify again.")]
    [InlineData(true, "That tool doesn't exist, or isn't yours.")]
    public async Task APassForWhatIsNoLongerSetIsRefused(bool isGone, string words)
    {
        _tools.Setup(t => t.SaveVerification(_tool, It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false)
            .Callback(() => _tools.Setup(t => t.GetTool(ToolId, It.IsAny<CancellationToken>())).ReturnsAsync(isGone ? null : _tool));

        var refused = await Assert.ThrowsAnyAsync<CommunityToolsException>(() => ChangeAsync("verify"));

        Assert.Equal(words, refused.Message);
    }

    [Theory]
    [Trait("Verifies", "PGSESS-006")]
    [InlineData(0)]
    [InlineData(3)]
    public async Task SessionModeIsEnteredOnlyWhileNobodyIsConnectedAtThatMoment(int connected)
    {
        _secrets.Setup(s => s.GetOutboundHeader(ToolId, It.IsAny<CancellationToken>())).ReturnsAsync(("X-PIU-Scores-Token", "a made-up value"));
        _tools.Setup(t => t.SaveUnlessConnected(_tool, It.IsAny<CancellationToken>())).ReturnsAsync(connected);

        var refused = await Record.ExceptionAsync(() => Settings().Handle(new SetToolWebhookCommand(ToolId, WebhookMode.PiuGameSession, Hook.ToString(), [MixEnum.Phoenix2]), CancellationToken.None));

        if (connected == 0) Assert.Null(refused);
        else Assert.StartsWith($"Switching to PIUGame session mode needs no connected players — {connected} ", Assert.IsType<PlayersAreConnectedException>(refused).Message);
        _tools.Verify(t => t.SaveUnlessConnected(_tool, It.IsAny<CancellationToken>()), Times.Once);
        _tools.Verify(t => t.Save(It.IsAny<Tool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-009")]
    [Trait("Verifies", "HOOKS-013")]
    public async Task ASaveThatStopsAfterAnyOfItsStepsNeverLeavesAnAddressThatIsNotVerifiedToSendTo()
    {
        await ChangeAsync("header");
        Assert.Equal((true, Hook), (_tool.CanDeliver, _tool.WebhookUrl));

        await ChangeAsync("secret");
        Assert.Equal((false, Hook), (_tool.CanDeliver, _tool.WebhookUrl));

        await ChangeAsync("address");
        Assert.Equal((false, "https://203.0.113.8/piu"), (_tool.CanDeliver, _tool.WebhookUrl?.ToString()));
    }
}

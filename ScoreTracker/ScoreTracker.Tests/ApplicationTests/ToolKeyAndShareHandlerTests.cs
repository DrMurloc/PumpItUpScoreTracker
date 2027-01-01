using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Moq;
using ScoreTracker.CommunityTools.Application;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.CommunityTools.Infrastructure;
using ScoreTracker.CommunityTools.Wiring;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ToolKeyAndShareHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid ToolId = Guid.Parse("aaaaaaaa-1111-1111-1111-111111111111");
    private static readonly Guid MakerId = Guid.Parse("bbbbbbbb-2222-2222-2222-222222222222");

    private static readonly Guid OtherMakerId = Guid.Parse("cccccccc-3333-3333-3333-333333333333");

    private static readonly Guid AdminId = Guid.Parse("E38954C4-B1B1-418A-93F6-C4B25C98B713");

    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IToolSecretReader> _secrets = new();
    private readonly Mock<IToolMakerBanRepository> _bans = new();
    private readonly Mock<IWebhookDeliveryClient> _webhooks = new();
    private readonly Mock<IToolKeyRepository> _keys = new();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly Mock<IToolRepository> _tools = new();
    private readonly Mock<IUserReader> _users = new();
    private readonly Mock<IBotClient> _bot = new();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();

    public ToolKeyAndShareHandlerTests()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(new ScoreTracker.Domain.Models.User(
            MakerId, Name.From("DrMurloc"), true, null, new Uri("https://example.com/a.png"), null));
        _tools.Setup(t => t.GetTool(ToolId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Tool.Create(ToolId, MakerId, Name.From("Planner"), Now));
        _tools.Setup(t => t.GetReadablePlayerIds(It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());
        _tools.Setup(t => t.Connect(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);
        MakersWithDiscord();
    }

    private void VerifyConnected(bool acceptsSession, Func<Times> times)
    {
        _tools.Verify(t => t.Connect(ToolId, MakerId, acceptsSession, Now, It.IsAny<CancellationToken>()), times);
    }

    private void VerifyNobodyConnected()
    {
        _tools.Verify(t => t.Connect(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    private ToolReach Reach()
    {
        return new ToolReach(_tools.Object, _users.Object);
    }

    private void MakersWithDiscord(params Guid[] makers)
    {
        _users.Setup(u => u.GetExternalLogins(It.IsAny<IEnumerable<Guid>>(), ToolReach.DiscordProvider,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, string _, CancellationToken _) =>
                (IReadOnlyDictionary<Guid, string>)ids.Where(makers.Contains)
                    .ToDictionary(id => id, id => $"discord-{id:N}"));
    }

    private void StrangersTool()
    {
        _tools.Setup(t => t.GetTool(ToolId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Tool.Create(ToolId, OtherMakerId, Name.From("Planner"), Now));
    }

    private ToolKeySaga KeySaga()
    {
        return new ToolKeySaga(_keys.Object, _tools.Object, _users.Object, _currentUser.Object,
            FakeDateTime.At(Now).Object, _activity.Object, _cache, NullLogger<ToolKeySaga>.Instance, Reach());
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-020")]
    public async Task AMintedKeyIsReturnedOnceAndStoredHashed()
    {
        _keys.Setup(k => k.GetKeys(ToolId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ToolApiKeyRecord>());
        string? storedHash = null;
        _keys.Setup(k => k.AddKey(ToolId, It.IsAny<Guid>(), "production", It.IsAny<string>(),
                It.IsAny<string>(), Now, It.IsAny<DateTimeOffset?>(), It.IsAny<CancellationToken>()))
            .Callback((Guid _, Guid _, string _, string hash, string _, DateTimeOffset _,
                DateTimeOffset? _, CancellationToken _) => storedHash = hash)
            .Returns(Task.CompletedTask);

        var minted = await KeySaga().Handle(
            new CreateToolApiKeyCommand(ToolId, "production", Now.AddDays(182)), CancellationToken.None);

        Assert.StartsWith(ApiKeyMint.Prefix, minted.Key);
        Assert.NotNull(storedHash);
        Assert.DoesNotContain(minted.Key, storedHash);
        Assert.Equal(ApiKeyMint.HashOf(minted.Key), storedHash);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-019")]
    public async Task AThirdLiveKeyIsRefused()
    {
        _keys.Setup(k => k.GetKeys(ToolId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ToolApiKeyRecord(Guid.NewGuid(), "a", "1111", Now, null, null, null),
                new ToolApiKeyRecord(Guid.NewGuid(), "b", "2222", Now, Now.AddDays(30), null, null)
            });

        await Assert.ThrowsAsync<ToolListingException>(() => KeySaga()
            .Handle(new CreateToolApiKeyCommand(ToolId, "c", null), CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-019")]
    public async Task RevokedAndExpiredKeysDoNotBlockANewOne()
    {
        _keys.Setup(k => k.GetKeys(ToolId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ToolApiKeyRecord(Guid.NewGuid(), "revoked", "1111", Now, null, null, Now),
                new ToolApiKeyRecord(Guid.NewGuid(), "expired", "2222", Now, Now.AddDays(-1), null, null)
            });

        var minted = await KeySaga().Handle(new CreateToolApiKeyCommand(ToolId, "fresh", null),
            CancellationToken.None);

        Assert.NotNull(minted.Key);
    }

    [Fact]
    [Trait("Verifies", "APIAUTH-003")]
    public async Task AMalformedBearerTokenNeverReachesTheDatabase()
    {
        var resolved = await KeySaga().Handle(new GetToolByApiKeyQuery("not-a-key"), CancellationToken.None);

        Assert.Null(resolved);
        _keys.Verify(k => k.ResolveToolByKeyHash(It.IsAny<string>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<CancellationToken>()), Times.Never);
        _activity.Verify(a => a.Increment(It.IsAny<Guid>(), It.IsAny<ToolActivityKind>(),
            It.IsAny<DateTimeOffset>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AWellFormedKeyIsLookedUpByItsHashNotItsText()
    {
        var (key, hash, _) = ApiKeyMint.Mint();
        _keys.Setup(k => k.ResolveToolByKeyHash(hash, Now, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ToolKeyResolution(ToolId, "production", IsExpired: false));

        var resolved = await KeySaga().Handle(new GetToolByApiKeyQuery(key), CancellationToken.None);

        Assert.Equal(new ToolKeyPrincipal(ToolId, "production"), resolved);
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-003")]
    public async Task ALiveKeyAddsOneToTheHoursTallyUnderItsName()
    {
        var (key, hash, _) = ApiKeyMint.Mint();
        _keys.Setup(k => k.ResolveToolByKeyHash(hash, Now, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ToolKeyResolution(ToolId, "production", IsExpired: false));

        await KeySaga().Handle(new GetToolByApiKeyQuery(key), CancellationToken.None);

        _activity.Verify(a => a.Increment(ToolId, ToolActivityKind.KeyUsed, Now, "production",
            It.IsAny<CancellationToken>()), Times.Once);
        _activity.Verify(a => a.Increment(ToolId, ToolActivityKind.KeyExpired, It.IsAny<DateTimeOffset>(),
            It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-003")]
    public async Task ARateLimitedRequestCountsUnderTheKeyThatResolvedRecently()
    {
        var (key, hash, _) = ApiKeyMint.Mint();
        _keys.Setup(k => k.ResolveToolByKeyHash(hash, Now, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ToolKeyResolution(ToolId, "production", IsExpired: false));
        var saga = KeySaga();
        await saga.Handle(new GetToolByApiKeyQuery(key), CancellationToken.None);

        var named = await saga.Handle(new RecordRateLimitedRequestCommand(key), CancellationToken.None);

        Assert.Equal(new ToolKeyPrincipal(ToolId, "production"), named);
        _activity.Verify(a => a.Increment(ToolId, ToolActivityKind.RateLimited, Now, "production",
            It.IsAny<CancellationToken>()), Times.Once);
        _keys.Verify(k => k.ResolveToolByKeyHash(It.IsAny<string>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "INSIGHT-003")]
    public async Task AKeyThatStopsResolvingStopsCountingRateLimitsAtOnce(bool expiredRatherThanRevoked)
    {
        var (key, hash, _) = ApiKeyMint.Mint();
        _keys.Setup(k => k.ResolveToolByKeyHash(hash, Now, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ToolKeyResolution(ToolId, "production", IsExpired: false));
        var saga = KeySaga();
        await saga.Handle(new GetToolByApiKeyQuery(key), CancellationToken.None);
        _keys.Setup(k => k.ResolveToolByKeyHash(hash, Now, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expiredRatherThanRevoked ? new ToolKeyResolution(ToolId, "production", IsExpired: true) : null);
        await saga.Handle(new GetToolByApiKeyQuery(key), CancellationToken.None);

        var named = await saga.Handle(new RecordRateLimitedRequestCommand(key), CancellationToken.None);

        Assert.Null(named);
        _activity.Verify(a => a.Increment(ToolId, ToolActivityKind.RateLimited, It.IsAny<DateTimeOffset>(),
            It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "INSIGHT-003")]
    public async Task ARateLimitedRequestOnAnUnseenCredentialCountsNothing(bool looksLikeAKey)
    {
        var credential = looksLikeAKey ? ApiKeyMint.Mint().Key : Guid.NewGuid().ToString();

        var named = await KeySaga().Handle(new RecordRateLimitedRequestCommand(credential), CancellationToken.None);

        Assert.Null(named);
        _activity.Verify(a => a.Increment(It.IsAny<Guid>(), It.IsAny<ToolActivityKind>(),
            It.IsAny<DateTimeOffset>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
        _keys.Verify(k => k.ResolveToolByKeyHash(It.IsAny<string>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-005")]
    public async Task ATallyThatCannotBeWrittenNeverFailsTheCall()
    {
        var (key, hash, _) = ApiKeyMint.Mint();
        _keys.Setup(k => k.ResolveToolByKeyHash(hash, Now, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ToolKeyResolution(ToolId, "production", IsExpired: false));
        _activity.Setup(a => a.Increment(It.IsAny<Guid>(), It.IsAny<ToolActivityKind>(), It.IsAny<DateTimeOffset>(),
                It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("deadlock victim"));
        var saga = KeySaga();

        var resolved = await saga.Handle(new GetToolByApiKeyQuery(key), CancellationToken.None);
        var rejected = await saga.Handle(new RecordRateLimitedRequestCommand(key), CancellationToken.None);

        Assert.Equal(new ToolKeyPrincipal(ToolId, "production"), resolved);
        Assert.Equal(new ToolKeyPrincipal(ToolId, "production"), rejected);
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-003")]
    public async Task AnUnknownKeyCountsNothing()
    {
        var (key, hash, _) = ApiKeyMint.Mint();
        _keys.Setup(k => k.ResolveToolByKeyHash(hash, Now, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ToolKeyResolution?)null);

        Assert.Null(await KeySaga().Handle(new GetToolByApiKeyQuery(key), CancellationToken.None));
        _activity.Verify(a => a.Increment(It.IsAny<Guid>(), It.IsAny<ToolActivityKind>(),
            It.IsAny<DateTimeOffset>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "APIAUTH-003")]
    [Trait("Verifies", "APIAUTH-004")]
    [Trait("Verifies", "INSIGHT-003")]
    public async Task AnExpiredKeyResolvesToNothing()
    {
        var (key, hash, _) = ApiKeyMint.Mint();
        _keys.Setup(k => k.ResolveToolByKeyHash(hash, Now, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ToolKeyResolution(ToolId, "production", IsExpired: true));

        Assert.Null(await KeySaga().Handle(new GetToolByApiKeyQuery(key), CancellationToken.None));
        _activity.Verify(a => a.Increment(ToolId, ToolActivityKind.KeyExpired, Now, "production",
            It.IsAny<CancellationToken>()), Times.Once);
        _activity.Verify(a => a.Increment(ToolId, ToolActivityKind.KeyUsed, It.IsAny<DateTimeOffset>(),
            It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-001")]
    public async Task AnotherMakersToolIsIndistinguishableFromOneThatDoesNotExist()
    {
        _tools.Setup(t => t.GetTool(ToolId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Tool.Create(ToolId, Guid.NewGuid(), Name.From("Someone else's"), Now));

        await Assert.ThrowsAsync<ToolNotFoundException>(() => KeySaga()
            .Handle(new CreateToolInviteLinkCommand(ToolId), CancellationToken.None));
    }

    private ToolAccessSaga AccessSaga()
    {
        return new ToolAccessSaga(_tools.Object, _users.Object, _currentUser.Object, FakeDateTime.At(Now).Object,
            Reach());
    }

    [Fact]
    [Trait("Verifies", "SHARE-008")]
    public async Task BlockingATooAlsoRevokesADirectGrant()
    {
        await AccessSaga().Handle(new BlockToolCommand(ToolId), CancellationToken.None);

        _tools.Verify(t => t.RevokeShare(ToolId, MakerId, Now, It.IsAny<CancellationToken>()), Times.Once);
        _tools.Verify(t => t.BlockTool(ToolId, MakerId, Now, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SHARE-008")]
    public async Task LiftingABlockConnectsNothingAndSaysWhenTheToolIsGone()
    {
        _tools.Setup(t => t.GetOwnerId(ToolId, It.IsAny<CancellationToken>())).ReturnsAsync(MakerId);
        await AccessSaga().Handle(new UnblockToolCommand(ToolId), CancellationToken.None);

        _tools.Setup(t => t.GetOwnerId(ToolId, It.IsAny<CancellationToken>())).ReturnsAsync((Guid?)null);
        await Assert.ThrowsAsync<ToolNotFoundException>(() => AccessSaga().Handle(new UnblockToolCommand(ToolId), CancellationToken.None));

        _tools.Verify(t => t.UnblockTool(ToolId, MakerId, It.IsAny<CancellationToken>()), Times.Once);
        _tools.Verify(t => t.GrantShare(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ShareSource>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SHARE-006")]
    public async Task ConnectingGrantsADirectShare()
    {
        await AccessSaga().Handle(new ConnectToolCommand(ToolId), CancellationToken.None);

        VerifyConnected(acceptsSession: false, Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PGSESS-005")]
    [Trait("Verifies", "TOOLDIR-010")]
    public async Task ConnectingToATooThatTurnedSessionModeOnMidDialogIsRefused()
    {
        _tools.Setup(t => t.GetTool(ToolId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SessionModeTool());

        await Assert.ThrowsAsync<ToolConsentMismatchException>(() => AccessSaga()
            .Handle(new ConnectToolCommand(ToolId), CancellationToken.None));

        VerifyNobodyConnected();
    }

    [Fact]
    [Trait("Verifies", "PGSESS-005")]
    public async Task ConnectingToASessionModeToolWithTheWarningAcknowledgedGrants()
    {
        _tools.Setup(t => t.GetTool(ToolId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SessionModeTool());

        await AccessSaga().Handle(new ConnectToolCommand(ToolId, true), CancellationToken.None);

        VerifyConnected(acceptsSession: true, Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PGSESS-005")]
    public async Task AcknowledgingASessionThatIsNoLongerAskedForStillConnects()
    {
        await AccessSaga().Handle(new ConnectToolCommand(ToolId, true), CancellationToken.None);

        VerifyConnected(acceptsSession: true, Times.Once);
    }

    [Theory]
    [Trait("Verifies", "PGSESS-005")]
    [InlineData(false, typeof(ToolConsentMismatchException))]
    [InlineData(true, typeof(ToolNotFoundException))]
    public async Task WhoeverIsTurnedAwayAtTheLastMomentReadsWhy(bool isGone, Type refusal)
    {
        _tools.Setup(t => t.Connect(ToolId, MakerId, false, Now, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _tools.Setup(t => t.GetOwnerId(ToolId, It.IsAny<CancellationToken>())).ReturnsAsync(isGone ? null : MakerId);

        await Assert.ThrowsAsync(refusal, () => AccessSaga().Handle(new ConnectToolCommand(ToolId), CancellationToken.None));
    }

    private static Tool SessionModeTool()
    {
        var tool = Tool.Create(ToolId, MakerId, Name.From("Tracker"), Now);
        tool.SetWebhook(WebhookMode.PiuGameSession, new Uri("https://tracker.example/hook"), 0, hasOutboundHeader: true);
        return tool;
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-005")]
    [Trait("Verifies", "SHARE-004")]
    public async Task CreatingAToolSavesItAndConnectsItsMakerAsPlayerOne()
    {
        var saga = ManagementSaga();

        var id = await saga.Handle(new CreateToolCommand("Planner"), CancellationToken.None);

        _tools.Verify(t => t.Save(It.Is<Tool>(tool => tool.Id == id && tool.OwnerUserId == MakerId), It.IsAny<CancellationToken>()), Times.Once);
        _tools.Verify(t => t.GrantShare(id, MakerId, ShareSource.Direct, Now,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private ToolManagementSaga ManagementSaga()
    {
        return new ToolManagementSaga(_tools.Object, _users.Object, _currentUser.Object,
            FakeDateTime.At(Now).Object, _mediator.Object, _secrets.Object, _webhooks.Object,
            Options.Create(new CommunityToolsConfiguration()), _bans.Object, Reach(),
            new DiscordNames(_bot.Object, _cache, NullLogger<DiscordNames>.Instance));
    }

    [Fact]
    [Trait("Verifies", "DELDATA-014")]
    [Trait("Verifies", "CONSOLE-005")]
    public async Task AnAccountScheduledForDeletionCannotRegisterATool()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetPendingAccountDeletionQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PendingAccountDeletion(Now, Now.AddDays(7)));

        await Assert.ThrowsAsync<ToolListingException>(() => ManagementSaga()
            .Handle(new CreateToolCommand("Planner"), CancellationToken.None));

        _tools.Verify(t => t.Save(It.IsAny<Tool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-005")]
    [Trait("Verifies", "REVIEW-012")]
    public async Task ABannedMakerCannotRegisterATool()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetPendingAccountDeletionQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PendingAccountDeletion?)null);
        _bans.Setup(b => b.GetBan(MakerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ToolMakerBan(MakerId, Now, Guid.NewGuid(), null));

        await Assert.ThrowsAsync<ToolListingException>(() => ManagementSaga()
            .Handle(new CreateToolCommand("Planner"), CancellationToken.None));

        _tools.Verify(t => t.Save(It.IsAny<Tool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-005")]
    public async Task SomebodyBannedWhoseAccountIsScheduledForDeletionIsToldOfTheDeletion()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetPendingAccountDeletionQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PendingAccountDeletion(Now, Now.AddDays(7)));
        _bans.Setup(b => b.GetBan(MakerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ToolMakerBan(MakerId, Now, Guid.NewGuid(), null));

        var refused = await Assert.ThrowsAsync<ToolListingException>(() => ManagementSaga()
            .Handle(new CreateToolCommand("Planner"), CancellationToken.None));

        Assert.Equal("Your account is scheduled for deletion, so you can't register a tool right now. Cancel the deletion first if you've changed your mind.", refused.Message);
        _tools.Verify(t => t.Save(It.IsAny<Tool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private ToolMakerBanSaga BanSaga(bool asAdmin = true)
    {
        _currentUser.SetupGet(c => c.User).Returns(new ScoreTracker.Domain.Models.User(
            asAdmin ? AdminId : MakerId, Name.From("DrMurloc"), true, null,
            new Uri("https://example.com/a.png"), null));

        return new ToolMakerBanSaga(_bans.Object, _currentUser.Object, FakeDateTime.At(Now).Object,
            _users.Object);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-011")]
    public async Task AnAdminCannotBanThemselves()
    {
        await Assert.ThrowsAsync<ToolListingException>(() => BanSaga()
            .Handle(new BanToolMakerCommand(AdminId, null), CancellationToken.None));

        _bans.Verify(b => b.Ban(It.IsAny<ToolMakerBan>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-011")]
    public async Task ABanRecordsWhoIssuedItAndWhen()
    {
        var target = Guid.NewGuid();

        await BanSaga().Handle(new BanToolMakerCommand(target, "  ads on the site  "),
            CancellationToken.None);

        _bans.Verify(b => b.Ban(It.Is<ToolMakerBan>(x =>
                x.UserId == target && x.BannedByUserId == AdminId && x.BannedAt == Now
                && x.Notes == "ads on the site"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-014")]
    public async Task BanningIsAdminOnly()
    {
        await Assert.ThrowsAsync<ToolNotFoundException>(() => BanSaga(asAdmin: false)
            .Handle(new BanToolMakerCommand(Guid.NewGuid(), null), CancellationToken.None));

        _bans.Verify(b => b.Ban(It.IsAny<ToolMakerBan>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [Trait("Verifies", "REVIEW-014")]
    [InlineData("approve")]
    [InlineData("reject")]
    [InlineData("ban")]
    [InlineData("lift")]
    [InlineData("read the bans")]
    public async Task WhatTheMaintainerDoesIsRefusedToAToolsOwnMaker(string what)
    {
        var tool = Tool.Create(ToolId, MakerId, Name.From("Planner"), Now, new Uri("https://github.com/example/planner"));
        tool.Describe(Name.From("Planner"), "Plans a session.", null, new Uri("https://github.com/example/planner"));
        tool.RequestListing(makerHasDiscord: true);
        _tools.Setup(t => t.GetTool(ToolId, It.IsAny<CancellationToken>())).ReturnsAsync(tool);
        Task Try() => what switch
        {
            "approve" => ManagementSaga().Handle(new ApproveToolCommand(ToolId, "Planner", "Plans a session.", null, "https://github.com/example/planner"), CancellationToken.None),
            "reject" => ManagementSaga().Handle(new RejectToolCommand(ToolId, "No."), CancellationToken.None),
            "ban" => BanSaga(asAdmin: false).Handle(new BanToolMakerCommand(OtherMakerId, null), CancellationToken.None),
            "lift" => BanSaga(asAdmin: false).Handle(new LiftToolMakerBanCommand(MakerId), CancellationToken.None),
            _ => BanSaga(asAdmin: false).Handle(new GetToolMakerBansQuery(), CancellationToken.None)
        };

        var refusal = await Assert.ThrowsAsync<ToolNotFoundException>(Try);

        Assert.Equal("That tool doesn't exist, or isn't yours.", refusal.Message);
        Assert.Equal(ToolVisibility.PendingApproval, tool.Visibility);
        _tools.Verify(t => t.Save(It.IsAny<Tool>(), It.IsAny<CancellationToken>()), Times.Never);
        _bans.VerifyNoOtherCalls();
    }

    [Theory]
    [Trait("Verifies", "REVIEW-005")]
    [InlineData("Planner", "Plans a session.", "https://planner.example/", "https://github.com/example/planner", true)]
    [InlineData("PLANNER", "Plans a session.", "https://planner.example/", "https://github.com/example/planner", false)]
    [InlineData("Planner", "Plans a set.", "https://planner.example/", "https://github.com/example/planner", false)]
    [InlineData("Planner", "Plans a session.", null, "https://github.com/example/planner", false)]
    [InlineData("Planner", "Plans a session.", "https://planner.example/", "https://github.com/example/another", false)]
    public async Task OnlyWhatTheMaintainerReadIsListed(string name, string? description, string? link, string? source, bool isListed)
    {
        SignedInAsTheMaintainer();
        var tool = Tool.Create(ToolId, MakerId, Name.From("Planner"), Now);
        tool.Describe(Name.From("Planner"), "Plans a session.", new Uri("https://planner.example"), new Uri("https://github.com/example/planner"));
        tool.RequestListing(makerHasDiscord: true);
        _tools.Setup(t => t.GetTool(ToolId, It.IsAny<CancellationToken>())).ReturnsAsync(tool);

        var refusal = await Record.ExceptionAsync(() => ManagementSaga().Handle(new ApproveToolCommand(ToolId, name, description, link, source), CancellationToken.None));

        Assert.Equal(isListed ? null : "Planner changed after you opened this page, so it isn't listed. Read it again, then approve it.", refusal?.Message);
        Assert.Equal(isListed ? ToolVisibility.Public : ToolVisibility.PendingApproval, tool.Visibility);
        _tools.Verify(t => t.Save(tool, It.IsAny<CancellationToken>()), Times.Exactly(isListed ? 1 : 0));
    }

    private void SignedInAsTheMaintainer()
    {
        _currentUser.SetupGet(c => c.User).Returns(new ScoreTracker.Domain.Models.User(
            AdminId, Name.From("Owner"), true, null, new Uri("https://example.com/a.png"), null));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-014")]
    public async Task TheQueueAndTheListOfEveryToolAnswerNothingToAnybodyElse()
    {
        var saga = ManagementSaga();

        Assert.Empty(await saga.Handle(new GetToolsAwaitingReviewQuery(), CancellationToken.None));
        Assert.Empty(await saga.Handle(new GetAllToolsQuery(), CancellationToken.None));
        Assert.Equal(0, await saga.Handle(new GetToolsAwaitingReviewCountQuery(), CancellationToken.None));
        Assert.Empty(await saga.Handle(new GetToolsInBriefQuery(), CancellationToken.None));

        _tools.VerifyNoOtherCalls();
    }

    private readonly Mock<IToolActivityRepository> _activity = new();

    private ToolMetricsSaga MetricsSaga()
    {
        return new ToolMetricsSaga(_activity.Object, _tools.Object, FakeDateTime.At(Now).Object);
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-003")]
    [Trait("Verifies", "TOOLDIR-007")]
    public async Task AClickOnAListedToolIncrementsTheHourlyTally()
    {
        var listed = Tool.Create(ToolId, MakerId, Name.From("Pumpout"), Now,
            new Uri("https://github.com/errlena/pumpout"), agreedToRulesAt: Now, kind: ToolKind.ListingOnly);
        listed.Describe(Name.From("Pumpout"), "A chart database.",
            new Uri("https://pumpout.example"), new Uri("https://github.com/errlena/pumpout"));
        listed.RequestListing(makerHasDiscord: true);
        listed.Approve(Now);
        _tools.Setup(t => t.GetTool(ToolId, It.IsAny<CancellationToken>())).ReturnsAsync(listed);

        await MetricsSaga().Handle(new RecordToolClickCommand(ToolId), CancellationToken.None);

        _activity.Verify(a => a.Increment(ToolId, ToolActivityKind.DirectoryClicked, Now, null,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-003")]
    [Trait("Verifies", "TOOLDIR-007")]
    public async Task AClickOnAnUnlistedToolIsNotCounted()
    {
        await MetricsSaga().Handle(new RecordToolClickCommand(ToolId), CancellationToken.None);

        _activity.Verify(a => a.Increment(It.IsAny<Guid>(), It.IsAny<ToolActivityKind>(),
            It.IsAny<DateTimeOffset>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SHARE-003")]
    [Trait("Verifies", "TOOLDIR-010")]
    public async Task AStrangerCannotConnectUntilTheMakerLinksDiscord()
    {
        StrangersTool();

        await Assert.ThrowsAsync<ToolDiscordRequiredException>(() => AccessSaga()
            .Handle(new ConnectToolCommand(ToolId), CancellationToken.None));

        VerifyNobodyConnected();
    }

    [Fact]
    [Trait("Verifies", "SHARE-003")]
    public async Task AStrangerConnectsOnceTheMakerHasLinkedDiscord()
    {
        StrangersTool();
        MakersWithDiscord(OtherMakerId);

        await AccessSaga().Handle(new ConnectToolCommand(ToolId), CancellationToken.None);

        VerifyConnected(acceptsSession: false, Times.Once);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-016")]
    public async Task AnInvitePreviewSaysWhetherTheToolCanTakePlayersYet()
    {
        var code = Guid.NewGuid();
        StrangersTool();
        _keys.Setup(k => k.ResolveToolByInviteCode(code, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid?)ToolId);

        var before = await KeySaga().Handle(new GetToolInvitePreviewQuery(code), CancellationToken.None);
        MakersWithDiscord(OtherMakerId);
        var after = await KeySaga().Handle(new GetToolInvitePreviewQuery(code), CancellationToken.None);

        Assert.False(before!.CanTakePlayers);
        Assert.True(after!.CanTakePlayers);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-008")]
    [Trait("Verifies", "TOOLDIR-004")]
    public async Task TheDirectoryListsOnlyToolsWhoseMakersCanBeReached()
    {
        var reachable = ListedTool(OtherMakerId, "Planner");
        var unreachable = ListedTool(Guid.NewGuid(), "Digger");
        _tools.Setup(t => t.GetToolsByVisibility(ToolVisibility.Public, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { reachable, unreachable });
        MakersWithDiscord(OtherMakerId);

        var directory = await AccessSaga().Handle(new GetPublicToolsQuery(), CancellationToken.None);

        Assert.Equal(new[] { reachable.Id }, directory.Select(t => t.Id));
    }

    private static Tool ListedTool(Guid maker, string name)
    {
        var source = new Uri("https://github.com/errlena/tool");
        var tool = Tool.Create(Guid.NewGuid(), maker, Name.From(name), Now, source, agreedToRulesAt: Now);
        tool.Describe(Name.From(name), "A tool.", null, source);
        tool.RequestListing(makerHasDiscord: true);
        tool.Approve(Now);
        return tool;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "SHARE-003")]
    public async Task TheApiReadsThePoolOnlyWhileTheMakerHasDiscordLinked(bool linked)
    {
        var direct = Guid.NewGuid();
        var pooled = Guid.NewGuid();
        _tools.Setup(t => t.GetOwnerId(ToolId, It.IsAny<CancellationToken>())).ReturnsAsync(OtherMakerId);
        _tools.Setup(t => t.GetReadablePlayerIds(ToolId, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { direct, pooled });
        _tools.Setup(t => t.GetReadablePlayerIds(ToolId, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { direct });
        if (linked) MakersWithDiscord(OtherMakerId);

        var readable = await AccessSaga().Handle(new GetToolReadablePlayersQuery(ToolId), CancellationToken.None);
        var canReadPooled = await AccessSaga()
            .Handle(new CanToolReadPlayerQuery(ToolId, pooled), CancellationToken.None);

        Assert.Contains(direct, readable);
        Assert.Equal(linked, readable.Contains(pooled));
        Assert.Equal(linked, canReadPooled);
    }

    [Fact]
    [Trait("Verifies", "SHARE-007")]
    public async Task APlayerIsReachedOnlyByPooledToolsWhoseMakersCanBeReached()
    {
        var player = Guid.NewGuid();
        var direct = Guid.NewGuid();
        var reachable = Guid.NewGuid();
        var unreachable = Guid.NewGuid();
        _tools.Setup(t => t.GetToolsReaching(player, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ToolsReaching(new[] { direct },
                new[] { new PooledTool(reachable, OtherMakerId), new PooledTool(unreachable, Guid.NewGuid()) }));
        MakersWithDiscord(OtherMakerId);

        var reading = await Reach().ToolIdsReading(player, CancellationToken.None);

        Assert.Equal(new[] { direct, reachable }.OrderBy(id => id), reading.OrderBy(id => id));
    }

    [Fact]
    [Trait("Verifies", "SHARE-007")]
    [Trait("Verifies", "ACCOUNT-009")]
    public async Task TheToolsReadingAPlayerAreNamedInOneQuestionTheOnesTheyConnectedFirst()
    {
        var direct = Guid.NewGuid();
        var pooled = Guid.NewGuid();
        _tools.Setup(t => t.GetToolsReaching(MakerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ToolsReaching(new[] { direct },
                new[] { new PooledTool(pooled, OtherMakerId), new PooledTool(direct, OtherMakerId), new PooledTool(Guid.NewGuid(), Guid.NewGuid()) }) { SharesWithAllTools = true });
        MakersWithDiscord(OtherMakerId);
        _tools.Setup(t => t.GetNames(It.Is<IReadOnlyCollection<Guid>>(ids => ids.ToHashSet().SetEquals(new[] { direct, pooled })),
            It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, string> { [pooled] = "Arrow Count", [direct] = "rank bot" });

        var reading = await AccessSaga().Handle(new GetToolsReadingMeQuery(), CancellationToken.None);

        Assert.True(reading.SharesWithAllTools);
        Assert.Equal(new[] { new ToolReadingMe("rank bot", true), new ToolReadingMe("Arrow Count", false) }, reading.Tools);
        _tools.Verify(t => t.GetTool(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-014")]
    public async Task AToolRecordCarriesTheMakersLinkedDiscordAccount()
    {
        const ulong discordId = 123456789012345678;
        _users.Setup(u => u.GetExternalLogins(It.IsAny<IEnumerable<Guid>>(), ToolReach.DiscordProvider,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, string> { [MakerId] = discordId.ToString() });
        _bot.Setup(b => b.GetUser(discordId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BotUser(discordId, "stepmaniac_77", "StepManiac"));
        _tools.Setup(t => t.CountKeysFor(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, int>());

        var record = await ManagementSaga().Handle(new GetToolQuery(ToolId), CancellationToken.None);

        Assert.Equal(discordId.ToString(), record!.MakerDiscordId);
        Assert.Equal("stepmaniac_77", record.MakerDiscordHandle);
        Assert.True(record.CanTakePlayers);
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-027")]
    [InlineData("its maker", true)]
    [InlineData("the maintainer", true)]
    [InlineData("somebody else", false)]
    public async Task AToolOpensForItsMakerAndTheMaintainerAndForNobodyElse(string who, bool opens)
    {
        var reader = who switch { "its maker" => MakerId, "the maintainer" => AdminId, _ => OtherMakerId };
        _currentUser.SetupGet(c => c.User).Returns(new ScoreTracker.Domain.Models.User(reader, Name.From("Somebody"), true, null, new Uri("https://example.com/a.png"), null));
        _tools.Setup(t => t.CountKeysFor(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, int>());

        var tool = await ManagementSaga().Handle(new GetToolQuery(ToolId), CancellationToken.None);

        Assert.Equal(opens ? ToolId : null, tool?.Id);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-003")]
    public async Task AskingToBeListedNeedsTheMakersDiscordLinked()
    {
        var source = new Uri("https://github.com/errlena/planner");
        var tool = Tool.Create(ToolId, MakerId, Name.From("Planner"), Now, source, agreedToRulesAt: Now);
        tool.Describe(Name.From("Planner"), "Plans what to push next.", null, source);
        _tools.Setup(t => t.GetTool(ToolId, It.IsAny<CancellationToken>())).ReturnsAsync(tool);

        await Assert.ThrowsAsync<ToolDiscordRequiredException>(() => ManagementSaga()
            .Handle(new RequestToolListingCommand(ToolId), CancellationToken.None));

        MakersWithDiscord(MakerId);
        await ManagementSaga().Handle(new RequestToolListingCommand(ToolId), CancellationToken.None);

        _tools.Verify(t => t.Save(It.Is<Tool>(x => x.Visibility == ToolVisibility.PendingApproval),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ToolOwnerAnswersWithoutASignedInUserAndNullForNoSuchTool()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(false);
        _currentUser.SetupGet(c => c.User).Throws(new InvalidOperationException("no signed-in user"));
        var saga = ManagementSaga();

        Assert.Equal(MakerId, await saga.Handle(new GetToolOwnerQuery(ToolId), CancellationToken.None));
        Assert.Null(await saga.Handle(new GetToolOwnerQuery(Guid.NewGuid()), CancellationToken.None));
    }
}

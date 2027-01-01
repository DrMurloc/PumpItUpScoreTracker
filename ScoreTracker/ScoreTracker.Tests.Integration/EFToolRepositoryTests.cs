using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.CommunityTools.Application;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.CommunityTools.Infrastructure;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.Data.Repositories;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFToolRepositoryTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 8, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly SqlServerFixture _fixture;

    public EFToolRepositoryTests(SqlServerFixture fixture)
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

    private EFToolRepository BuildRepository()
    {
        return new EFToolRepository(_fixture.DbContextFactory);
    }

    private ToolReach Reach(EFToolRepository repository)
    {
        return new ToolReach(repository,
            new EFUserRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions())));
    }

    private async Task<Guid> SeedMaker(bool discordLinked)
    {
        var maker = await new TestDataSeeder(_fixture.DbContextFactory).SeedUserAsync();
        if (!discordLinked) return maker;

        await using var context = await _fixture.DbContextFactory.CreateDbContextAsync();
        context.ExternalLogin.Add(new ExternalLoginEntity
        {
            LoginProvider = ToolReach.DiscordProvider,
            ExternalId = Random.Shared.NextInt64(100_000_000_000_000_000, 999_999_999_999_999_999).ToString(),
            UserId = maker
        });
        await context.SaveChangesAsync();
        return maker;
    }

    private async Task UnlinkDiscord(Guid maker)
    {
        await using var context = await _fixture.DbContextFactory.CreateDbContextAsync();
        await context.ExternalLogin
            .Where(e => e.UserId == maker && e.LoginProvider == ToolReach.DiscordProvider)
            .ExecuteDeleteAsync();
    }

    private async Task<Tool> SaveTool(EFToolRepository repository, string name, bool makerHasDiscord = true,
        Action<Tool>? configure = null)
    {
        var tool = Tool.Create(Guid.NewGuid(), await SeedMaker(makerHasDiscord), Name.From(name), Now);
        configure?.Invoke(tool);
        await repository.Save(tool);
        return tool;
    }

    private static void PublicAndPooled(Tool tool)
    {
        tool.Describe(Name.From(tool.Name.ToString()), "A tool", new Uri("https://example.com"),
            new Uri("https://github.com/errlena/a-tool"));
        tool.RequestListing(makerHasDiscord: true);
        tool.Approve(Now);
        tool.SetAcceptsAllToolsShare(true);
    }

    [Fact]
    [Trait("Verifies", "PGSESS-002")]
    [Trait("Verifies", "SHARE-001")]
    public async Task ASessionModeToolIsNeverReachedByBlanketConsent()
    {
        var repository = BuildRepository();
        var reach = Reach(repository);
        var player = Guid.NewGuid();
        await repository.SetShareWithAllTools(player, true, Now);

        var scorePush = await SaveTool(repository, "Planner", configure: t =>
        {
            PublicAndPooled(t);
            t.SetWebhook(WebhookMode.ScorePush, new Uri("https://planner.example/hook"), 0, hasOutboundHeader: true);
        });
        var session = await SaveTool(repository, "Tracker", configure: t =>
        {
            PublicAndPooled(t);
            t.SetWebhook(WebhookMode.PiuGameSession, new Uri("https://tracker.example/hook"), 0, hasOutboundHeader: true);
        });

        var reading = await reach.ToolIdsReading(player, CancellationToken.None);

        Assert.Contains(scorePush.Id, reading);
        Assert.True((await reach.ToolsReading(player, CancellationToken.None)).SharesWithAllTools);
        Assert.False((await reach.ToolsReading(Guid.NewGuid(), CancellationToken.None)).SharesWithAllTools);
        Assert.DoesNotContain(session.Id, reading);
        Assert.False(await reach.CanRead(session.Id, player, CancellationToken.None));
        Assert.DoesNotContain(player, await reach.ReadablePlayerIds(session.Id, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "SHARE-007")]
    public async Task OnlyTheToolsAskedForAreNamed()
    {
        var repository = BuildRepository();
        var planner = await SaveTool(repository, "Planner");
        var tracker = await SaveTool(repository, "Tracker");
        await SaveTool(repository, "Digger");

        Assert.Equal(new[] { "Planner", "Tracker" }, (await repository.GetNames(new[] { tracker.Id, planner.Id })).Values.Order());
        Assert.Empty(await repository.GetNames(Array.Empty<Guid>()));
    }

    [Fact]
    [Trait("Verifies", "SHARE-003")]
    public async Task AToolWhoseMakerHasNoDiscordIsNeverReachedByBlanketConsent()
    {
        var repository = BuildRepository();
        var reach = Reach(repository);
        var player = Guid.NewGuid();
        await repository.SetShareWithAllTools(player, true, Now);

        var linked = await SaveTool(repository, "Planner", configure: PublicAndPooled);
        var unlinked = await SaveTool(repository, "Digger", makerHasDiscord: false, configure: PublicAndPooled);

        var reading = await reach.ToolIdsReading(player, CancellationToken.None);

        Assert.Contains(linked.Id, reading);
        Assert.DoesNotContain(unlinked.Id, reading);
        Assert.False(await reach.CanRead(unlinked.Id, player, CancellationToken.None));
        Assert.DoesNotContain(player, await reach.ReadablePlayerIds(unlinked.Id, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "SHARE-011")]
    public async Task MovingToolsHandsOverThatAccountsToolsAndNoOneElses()
    {
        var repository = BuildRepository();
        var planner = await SaveTool(repository, "Planner");
        var sheet = Tool.Create(Guid.NewGuid(), planner.OwnerUserId, Name.From("Sheet"), Now,
            kind: ToolKind.ListingOnly);
        await repository.Save(sheet);
        var strangers = await SaveTool(repository, "Digger");
        var survivor = await SeedMaker(discordLinked: true);

        var moved = await repository.MoveTools(planner.OwnerUserId, survivor);

        var both = new[] { planner.Id, sheet.Id }.Order().ToArray();
        Assert.Equal(both, moved.Order().ToArray());
        Assert.Equal(both, (await repository.GetToolsOwnedBy(survivor)).Select(t => t.Id).Order().ToArray());
        Assert.Empty(await repository.GetToolsOwnedBy(planner.OwnerUserId));
        Assert.Equal(strangers.OwnerUserId, await repository.GetOwnerId(strangers.Id));
    }

    [Fact]
    [Trait("Verifies", "SHARE-001")]
    public async Task AListingOnlyToolIsNeverReachedByBlanketConsent()
    {
        var repository = BuildRepository();
        var reach = Reach(repository);
        var player = Guid.NewGuid();
        await repository.SetShareWithAllTools(player, true, Now);

        var integrated = await SaveTool(repository, "Planner", configure: PublicAndPooled);
        var listing = Tool.Create(Guid.NewGuid(), await SeedMaker(discordLinked: true), Name.From("Sheet"), Now,
            kind: ToolKind.ListingOnly);
        PublicAndPooled(listing);
        await repository.Save(listing);

        var reading = await reach.ToolIdsReading(player, CancellationToken.None);

        Assert.Contains(integrated.Id, reading);
        Assert.DoesNotContain(listing.Id, reading);
        Assert.False(await reach.CanRead(listing.Id, player, CancellationToken.None));
        Assert.DoesNotContain(player, await reach.ReadablePlayerIds(listing.Id, CancellationToken.None));
        Assert.Equal(0, await reach.CountConnectedPlayers(listing.Id, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-012")]
    [Trait("Verifies", "REVIEW-013")]
    [Trait("Verifies", "SHARE-001")]
    public async Task ABannedMakersToolReadsNobody()
    {
        var repository = BuildRepository();
        var reach = Reach(repository);
        var bans = new EFToolMakerBanRepository(_fixture.DbContextFactory);
        var player = Guid.NewGuid();
        await repository.SetShareWithAllTools(player, true, Now);

        var tool = await SaveTool(repository, "Digger", configure: PublicAndPooled);
        var deliberate = Guid.NewGuid();
        await repository.GrantShare(tool.Id, deliberate, ShareSource.Direct, Now);

        Assert.True(await reach.CanRead(tool.Id, deliberate, CancellationToken.None));

        await bans.Ban(new ToolMakerBan(tool.OwnerUserId, Now, Guid.NewGuid(), "ads on the site"));

        Assert.Empty(await reach.ReadablePlayerIds(tool.Id, CancellationToken.None));
        Assert.False(await reach.CanRead(tool.Id, deliberate, CancellationToken.None));
        Assert.DoesNotContain(tool.Id, await reach.ToolIdsReading(player, CancellationToken.None));

        await bans.Lift(tool.OwnerUserId);

        Assert.True(await reach.CanRead(tool.Id, deliberate, CancellationToken.None));
        Assert.Contains(tool.Id, await reach.ToolIdsReading(player, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "SHARE-003")]
    public async Task ADeliberateGrantSurvivesTheMakerUnlinkingDiscord()
    {
        var repository = BuildRepository();
        var reach = Reach(repository);
        var pooled = Guid.NewGuid();
        var granted = Guid.NewGuid();
        await repository.SetShareWithAllTools(pooled, true, Now);

        var tool = await SaveTool(repository, "Digger", configure: PublicAndPooled);
        await repository.GrantShare(tool.Id, granted, ShareSource.Direct, Now);
        Assert.True(await reach.CanRead(tool.Id, pooled, CancellationToken.None));

        await UnlinkDiscord(tool.OwnerUserId);

        Assert.True(await reach.CanRead(tool.Id, granted, CancellationToken.None));
        Assert.False(await reach.CanRead(tool.Id, pooled, CancellationToken.None));
    }

    private static readonly Uri Hook = new("https://tracker.example/hook");

    private static void GetsSessions(Tool tool) => tool.SetWebhook(WebhookMode.PiuGameSession, Hook, 0, hasOutboundHeader: true);

    [Theory]
    [Trait("Verifies", "PGSESS-006")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SessionModeIsNotSavedWhileSomebodyButTheMakerIsConnected(bool isMakerBanned)
    {
        var repository = BuildRepository();
        var player = Guid.NewGuid();
        var tool = await SaveTool(repository, "Tracker");
        await repository.GrantShare(tool.Id, tool.OwnerUserId, ShareSource.Direct, Now);
        await repository.GrantShare(tool.Id, player, ShareSource.Direct, Now);
        if (isMakerBanned)
            await new EFToolMakerBanRepository(_fixture.DbContextFactory).Ban(new ToolMakerBan(tool.OwnerUserId, Now, Guid.NewGuid(), null));
        GetsSessions(tool);

        Assert.Equal(1, await repository.SaveUnlessConnected(tool));
        Assert.Equal(WebhookMode.None, (await repository.GetTool(tool.Id))!.WebhookMode);

        await repository.RevokeShare(tool.Id, player, Now);
        Assert.Equal(0, await repository.SaveUnlessConnected(tool));
        Assert.Equal(WebhookMode.PiuGameSession, (await repository.GetTool(tool.Id))!.WebhookMode);
    }

    [Theory]
    [Trait("Verifies", "PGSESS-005")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ASessionModeToolTakesOnlyWhoeverAcceptedThat(bool accepts)
    {
        var repository = BuildRepository();
        var player = Guid.NewGuid();
        var tool = await SaveTool(repository, "Tracker", configure: GetsSessions);

        Assert.Equal(accepts, await repository.Connect(tool.Id, player, accepts, Now));

        Assert.Equal(accepts ? 1 : 0, (await repository.GetSharesForUser(player)).Count);
    }

    [Fact]
    [Trait("Verifies", "PGSESS-005")]
    [Trait("Verifies", "PGSESS-006")]
    public async Task OfAPlayerWhoConnectsAndAMakerWhoSwitchesAtTheSameMomentOneIsRefused()
    {
        var repository = BuildRepository();

        for (var i = 0; i < 20; i++)
        {
            var tool = await SaveTool(repository, $"Tracker {i}");
            GetsSessions(tool);

            var connecting = repository.Connect(tool.Id, Guid.NewGuid(), acceptsSession: false, Now);
            var switching = repository.SaveUnlessConnected(tool);

            Assert.NotEqual(await connecting, await switching == 0);
        }
    }

    [Fact]
    [Trait("Verifies", "REVIEW-005")]
    public async Task WordsSavedInTheMomentOfAnApprovalAreNeverListedWithIt()
    {
        var repository = BuildRepository();

        for (var i = 0; i < 20; i++)
        {
            var read = await SaveTool(repository, $"Planner {i}", configure: t =>
            {
                t.Describe(t.Name, "What was read", null, new Uri("https://github.com/errlena/a-tool"));
                t.RequestListing(makerHasDiscord: true);
            });
            var changed = (await repository.GetTool(read.Id))!;
            changed.Describe(changed.Name, "What was not", null, changed.RepositoryUrl);
            read.Approve(Now);

            await Task.WhenAll(repository.Save(read), repository.Save(changed));

            var stored = (await repository.GetTool(read.Id))!;
            Assert.Equal(stored.Visibility == ToolVisibility.Public, stored.Description == "What was read");
        }
    }

    [Fact]
    [Trait("Verifies", "PGSESS-006")]
    public async Task ALateSaveDoesNotPutSessionModeBack()
    {
        var repository = BuildRepository();
        var late = await SaveTool(repository, "Tracker", configure: GetsSessions);
        var meanwhile = (await repository.GetTool(late.Id))!;
        meanwhile.SetWebhook(WebhookMode.ScorePush, Hook, 0, hasOutboundHeader: true);
        await repository.Save(meanwhile);

        await Assert.ThrowsAsync<ToolWebhookModeException>(() => repository.Save(late));

        Assert.Equal(WebhookMode.ScorePush, (await repository.GetTool(late.Id))!.WebhookMode);
    }

    [Fact]
    [Trait("Verifies", "PGSESS-006")]
    public async Task AToolThatWasDeletedDoesNotComeBack()
    {
        var repository = BuildRepository();
        var tool = await SaveTool(repository, "Tracker", configure: GetsSessions);
        await repository.DeleteTool(tool.Id);

        await Assert.ThrowsAsync<ToolNotFoundException>(() => repository.SaveUnlessConnected(tool));
        Assert.False(await repository.Connect(tool.Id, Guid.NewGuid(), acceptsSession: true, Now));

        Assert.Null(await repository.GetTool(tool.Id));
    }

    [Theory]
    [Trait("Verifies", "HOOKS-012")]
    [InlineData("nothing", true)]
    [InlineData("the listing", true)]
    [InlineData("the address", false)]
    [InlineData("the secret", false)]
    [InlineData("everything", false)]
    public async Task AVerificationHoldsForWhatWasCheckedAndTouchesNothingElse(string changed, bool holds)
    {
        var repository = BuildRepository();
        var secrets = new EFToolSecretReader(_fixture.DbContextFactory, Moq.Mock.Of<IToolSecretProtector>());
        var tool = await SaveTool(repository, "Planner", configure: t =>
        {
            t.Describe(t.Name, "A tool", null, new Uri("https://github.com/errlena/a-tool"));
            t.RequestListing(makerHasDiscord: true);
            t.SetWebhook(WebhookMode.ScorePush, Hook, 0, hasOutboundHeader: true);
        });
        await secrets.SetVerificationSecretHash(tool.Id, "checked");
        var meanwhile = (await repository.GetTool(tool.Id))!;
        if (changed == "the listing") meanwhile.Approve(Now);
        if (changed == "the address") meanwhile.SetWebhook(WebhookMode.ScorePush, new Uri("https://elsewhere.example/hook"), 0, hasOutboundHeader: true);
        if (changed == "the secret") await secrets.SetVerificationSecretHash(tool.Id, "another");
        await repository.Save(meanwhile);
        if (changed == "everything") await repository.DeleteTool(tool.Id);

        tool.MarkWebhookVerified(Now);
        Assert.Equal(holds, await repository.SaveVerification(tool, "checked"));

        var stored = await repository.GetTool(tool.Id);
        if (changed == "everything") Assert.Null(stored);
        else Assert.Equal((meanwhile.Visibility, meanwhile.WebhookUrl, holds), (stored!.Visibility, stored.WebhookUrl, stored.CanDeliver));
    }

    [Fact]
    [Trait("Verifies", "PGSESS-002")]
    [Trait("Verifies", "SHARE-001")]
    public async Task ASessionModeToolStillReadsThePlayersWhoGrantedItDirectly()
    {
        var repository = BuildRepository();
        var reach = Reach(repository);
        var player = Guid.NewGuid();
        var session = await SaveTool(repository, "Tracker", configure: t =>
        {
            PublicAndPooled(t);
            t.SetWebhook(WebhookMode.PiuGameSession, new Uri("https://tracker.example/hook"), 0, hasOutboundHeader: true);
        });

        await repository.GrantShare(session.Id, player, ShareSource.Direct, Now);

        Assert.True(await reach.CanRead(session.Id, player, CancellationToken.None));
        Assert.Contains(session.Id, await reach.ToolIdsReading(player, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "SHARE-001")]
    [Trait("Verifies", "SHARE-007")]
    [Trait("Verifies", "SHARE-008")]
    public async Task ABlockRemovesOnePooledToolAndLeavesTheRest()
    {
        var repository = BuildRepository();
        var reach = Reach(repository);
        var player = Guid.NewGuid();
        await repository.SetShareWithAllTools(player, true, Now);

        var kept = await SaveTool(repository, "Planner", configure: PublicAndPooled);
        var blocked = await SaveTool(repository, "Unwanted", configure: PublicAndPooled);
        await repository.BlockTool(blocked.Id, player, Now);

        var reading = await reach.ToolIdsReading(player, CancellationToken.None);

        Assert.Contains(kept.Id, reading);
        Assert.DoesNotContain(blocked.Id, reading);
    }

    [Fact]
    [Trait("Verifies", "SHARE-005")]
    public async Task OptingOutOfThePoolKeepsDirectGrants()
    {
        var repository = BuildRepository();
        var reach = Reach(repository);
        var pooled = Guid.NewGuid();
        var granted = Guid.NewGuid();
        await repository.SetShareWithAllTools(pooled, true, Now);

        var tool = await SaveTool(repository, "Picky", configure: t =>
        {
            PublicAndPooled(t);
            t.SetAcceptsAllToolsShare(false);
        });
        await repository.GrantShare(tool.Id, granted, ShareSource.Direct, Now);

        var readable = await reach.ReadablePlayerIds(tool.Id, CancellationToken.None);

        Assert.Contains(granted, readable);
        Assert.DoesNotContain(pooled, readable);
    }

    [Fact]
    [Trait("Verifies", "SHARE-001")]
    public async Task APrivateToolIsInThePoolOnTheSameTermsAsAListedOne()
    {
        var repository = BuildRepository();
        var reach = Reach(repository);
        var player = Guid.NewGuid();
        await repository.SetShareWithAllTools(player, true, Now);

        var unlisted = await SaveTool(repository, "Unlisted");

        Assert.Equal(ToolVisibility.Private, unlisted.Visibility);
        Assert.Null(unlisted.RepositoryUrl);
        Assert.True(await reach.CanRead(unlisted.Id, player, CancellationToken.None));
        Assert.Contains(player, await reach.ReadablePlayerIds(unlisted.Id, CancellationToken.None));
        Assert.Contains(unlisted.Id, await reach.ToolIdsReading(player, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "SHARE-003")]
    public async Task APrivateToolWhoseMakerHasNoDiscordIsNotInThePool()
    {
        var repository = BuildRepository();
        var reach = Reach(repository);
        var player = Guid.NewGuid();
        await repository.SetShareWithAllTools(player, true, Now);

        var tool = await SaveTool(repository, "Unlisted", makerHasDiscord: false);

        Assert.False(await reach.CanRead(tool.Id, player, CancellationToken.None));
        Assert.DoesNotContain(tool.Id, await reach.ToolIdsReading(player, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "SHARE-006")]
    [Trait("Verifies", "SHARE-008")]
    public async Task RevokingStopsReadsAndReconnectingResumesThem()
    {
        var repository = BuildRepository();
        var reach = Reach(repository);
        var player = Guid.NewGuid();
        var tool = await SaveTool(repository, "Planner");

        await repository.GrantShare(tool.Id, player, ShareSource.Direct, Now);
        await repository.RevokeShare(tool.Id, player, Now.AddMinutes(1));
        Assert.False(await reach.CanRead(tool.Id, player, CancellationToken.None));

        await repository.GrantShare(tool.Id, player, ShareSource.Direct, Now.AddMinutes(2));
        Assert.True(await reach.CanRead(tool.Id, player, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-023")]
    [Trait("Verifies", "PGSESS-006")]
    [Trait("Verifies", "TOOLDIR-005")]
    public async Task ConnectedPlayerCountIncludesThePool()
    {
        var repository = BuildRepository();
        var reach = Reach(repository);
        var pooled = Guid.NewGuid();
        var direct = Guid.NewGuid();
        await repository.SetShareWithAllTools(pooled, true, Now);

        var tool = await SaveTool(repository, "Planner", configure: PublicAndPooled);
        await repository.GrantShare(tool.Id, direct, ShareSource.Direct, Now);

        Assert.Equal(2, await reach.CountConnectedPlayers(tool, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-005")]
    [Trait("Verifies", "ADMIN-020")]
    public async Task ToolsAreCountedByWhoSeesThemAndListedInBriefWithEveryState()
    {
        var repository = BuildRepository();
        await SaveTool(repository, "Zebra", configure: PublicAndPooled);
        await SaveTool(repository, "Ant");
        await SaveTool(repository, "Bee", configure: tool =>
        {
            tool.Describe(tool.Name, "Counts bees", new Uri("https://example.com"), new Uri("https://github.com/errlena/a-tool"));
            tool.RequestListing(makerHasDiscord: true);
        });

        Assert.Equal(1, await repository.CountByVisibility(ToolVisibility.PendingApproval));
        Assert.Equal([("Ant", null), ("Bee", "Counts bees"), ("Zebra", "A tool")], (await repository.GetAllInBrief()).Select(tool => (tool.Name, tool.Description)));
    }
}

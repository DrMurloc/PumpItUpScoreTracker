using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.CommunityTools.Application;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.CommunityTools.Infrastructure;
using ScoreTracker.CommunityTools.Infrastructure.Entities;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.Data.Repositories;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class MyCommunityToolsTests : IAsyncLifetime
{
    private const int StatementsForThePage = 12;

    private static readonly DateTimeOffset Now = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seeder;
    private Guid _me;

    public MyCommunityToolsTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seeder = new TestDataSeeder(fixture.DbContextFactory);
    }

    private EFToolRepository Tools => new(_fixture.DbContextFactory);

    public async Task InitializeAsync()
    {
        await _fixture.ResetAsync();
        _me = await _seeder.SeedUserAsync("NIGHTJAR");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private ToolAccessSaga Site(ReadWatch? watch = null)
    {
        var factory = watch?.On(_fixture) ?? _fixture.DbContextFactory;
        var (tools, users) = (new EFToolRepository(factory), new EFUserRepository(factory, new MemoryCache(new MemoryCacheOptions())));
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.User).Returns(new User(_me, Name.From("NIGHTJAR"), true, null, new Uri("https://example.invalid/a.png"), null));
        var clock = new Mock<IDateTimeOffsetAccessor>();
        clock.SetupGet(c => c.Now).Returns(Now);
        return new ToolAccessSaga(tools, users, currentUser.Object, clock.Object, new ToolReach(tools, users));
    }

    private async Task<Guid> SeedMaker(string name)
    {
        var maker = await _seeder.SeedUserAsync(name);
        await using var context = await _fixture.DbContextFactory.CreateDbContextAsync();
        context.ExternalLogin.Add(new ExternalLoginEntity { LoginProvider = ToolReach.DiscordProvider, ExternalId = $"{maker:N}", UserId = maker });
        await context.SaveChangesAsync();
        return maker;
    }

    private async Task<Tool> SeedTool(string name, bool isListed = false, Guid? maker = null, WebhookMode mode = WebhookMode.None, ToolKind kind = ToolKind.Integrated, bool takesEverybody = true)
    {
        var tool = Tool.Rehydrate(Guid.NewGuid(), maker ?? await SeedMaker($"Maker of {name}"), Name.From(name), "Words about it", new Uri("https://tool.example"),
            isListed ? ToolVisibility.Public : ToolVisibility.Private, takesEverybody, mode, mode == WebhookMode.None ? null : new Uri("https://tool.example/in"),
            Array.Empty<ScoreTracker.SharedKernel.Enums.MixEnum>(), Now.AddDays(-90), isListed ? Now : null, null, null, new Uri("https://github.com/example/tool"), "example", Now, kind);
        await Tools.Save(tool);
        return tool;
    }

    [Theory]
    [InlineData(8, 0)]
    [InlineData(8, 3)]
    [InlineData(20, 9)]
    [Trait("Verifies", "TOOLDIR-003")]
    public async Task ThePageAsksTheDatabaseTwelveTimesAtMostHoweverManyToolsThereAre(int reading, int others)
    {
        await Tools.SetShareWithAllTools(_me, true, Now);
        for (var i = 0; i < reading; i++) await SeedTool($"Tool {i}", isListed: i % 3 == 0);
        for (var i = 0; i < others; i++) await SeedTool($"Other {i}", isListed: true, takesEverybody: false);
        var watch = new ReadWatch();

        var answer = await Site(watch).Handle(new GetMyCommunityToolsQuery(), CancellationToken.None);

        Assert.Equal((reading, others), (answer.ReadingMe.Count, answer.Others.Count));
        Assert.All(answer.ReadingMe.Concat(answer.Others), tool => Assert.Equal($"Maker of {tool.Name}", tool.MakerName));
        Assert.True(watch.Reads.Count <= StatementsForThePage, $"{watch.Reads.Count} statements:{Environment.NewLine}{string.Join(Environment.NewLine, watch.Reads.Select(read => read.Sql))}");
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-005")]
    [Trait("Verifies", "SHARE-001")]
    public async Task EveryKindOfToolHasAsManyPlayersCountedTogetherAsOneByOne()
    {
        var banned = await SeedMaker("PEPPERJACK");
        var sharingMaker = await SeedMaker("Kiri");
        var tools = new[]
        {
            await SeedTool("Step Stats", isListed: true, maker: sharingMaker),
            await SeedTool("Stream Overlay", isListed: true, takesEverybody: false),
            await SeedTool("Step Ledger", isListed: true, mode: WebhookMode.PiuGameSession),
            await SeedTool("Chart Digger", isListed: true, kind: ToolKind.ListingOnly),
            await SeedTool("Combo Radar", isListed: true, maker: banned)
        };
        await Tools.SetShareWithAllTools(sharingMaker, true, Now);
        foreach (var at in Enumerable.Range(0, 5)) await Tools.SetShareWithAllTools(await _seeder.SeedUserAsync($"Sharing {at}"), true, Now);
        var connected = await _seeder.SeedUserAsync("Connected");
        var both = await _seeder.SeedUserAsync("Both");
        var blocks = await _seeder.SeedUserAsync("Blocks");
        await Tools.SetShareWithAllTools(both, true, Now);
        await Tools.SetShareWithAllTools(blocks, true, Now);
        await Tools.SetShareWithAllTools(await _seeder.SeedUserAsync("Stopped"), false, Now);
        foreach (var tool in tools)
        {
            foreach (var player in new[] { connected, both, tool.OwnerUserId }) await Tools.GrantShare(tool.Id, player, ShareSource.Direct, Now);
            await Tools.GrantShare(tool.Id, blocks, ShareSource.Direct, Now);
            await Tools.RevokeShare(tool.Id, blocks, Now);
            await Tools.BlockTool(tool.Id, blocks, Now);
        }

        await using (var context = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            context.Set<ToolMakerBanEntity>().Add(new ToolMakerBanEntity { UserId = banned, BannedAt = Now });
            await context.SaveChangesAsync();
        }

        var reach = new ToolReach(Tools, new EFUserRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions())));
        var counted = await Tools.CountPlayersOf(tools.Select(tool => tool.Id).ToArray());

        Assert.Equal(new[] { 7, 2, 2, 2, 0 }, tools.Select(tool => counted[tool.Id]));
        foreach (var tool in tools) Assert.Equal(await reach.CountConnectedPlayers(tool, true, CancellationToken.None), counted[tool.Id]);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-011")]
    [Trait("Verifies", "SHARE-008")]
    public async Task OffMeansOffAndLiftingTheBlockLeavesNoConnection()
    {
        await Tools.SetShareWithAllTools(_me, true, Now);
        var coach = await SeedTool("Combo Coach", isListed: true);
        var site = Site();
        await site.Handle(new ConnectToolCommand(coach.Id), CancellationToken.None);

        await site.Handle(new DisconnectToolCommand(coach.Id), CancellationToken.None);
        Assert.True(await site.Handle(new CanToolReadPlayerQuery(coach.Id, _me), CancellationToken.None));
        await site.Handle(new BlockToolCommand(coach.Id), CancellationToken.None);
        Assert.False(await site.Handle(new CanToolReadPlayerQuery(coach.Id, _me), CancellationToken.None));
        Assert.Empty((await site.Handle(new GetMyCommunityToolsQuery(), CancellationToken.None)).ReadingMe);

        await site.Handle(new UnblockToolCommand(coach.Id), CancellationToken.None);

        var again = Assert.Single((await site.Handle(new GetMyCommunityToolsQuery(), CancellationToken.None)).ReadingMe);
        Assert.Equal((coach.Id, null), (again.Id, again.ConnectedAt));
    }

    [Theory]
    [Trait("Verifies", "SHARE-008")]
    [InlineData(WebhookMode.None, false)]
    [InlineData(WebhookMode.PiuGameSession, true)]
    public async Task ABlockHoldsWhenTheToolTakesWhoeverSharesOnlyLater(WebhookMode mode, bool takesEverybody)
    {
        await Tools.SetShareWithAllTools(_me, true, Now);
        var tool = await SeedTool("Step Ledger", mode: mode, takesEverybody: takesEverybody);
        var site = Site();
        await site.Handle(new ConnectToolCommand(tool.Id, true), CancellationToken.None);

        await site.Handle(new BlockToolCommand(tool.Id), CancellationToken.None);
        tool.SetAcceptsAllToolsShare(true);
        tool.SetWebhook(WebhookMode.None, null, 0, false);
        await Tools.Save(tool);

        Assert.False(await site.Handle(new CanToolReadPlayerQuery(tool.Id, _me), CancellationToken.None));
        await site.Handle(new UnblockToolCommand(tool.Id), CancellationToken.None);
        Assert.True(await site.Handle(new CanToolReadPlayerQuery(tool.Id, _me), CancellationToken.None));
    }
}

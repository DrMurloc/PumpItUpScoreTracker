using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.CommunityTools.Application;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.CommunityTools.Infrastructure;
using ScoreTracker.CommunityTools.Wiring;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.Data.Repositories;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class ToolReviewQueryTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);

    private static readonly User Maintainer = new(Guid.Parse("E38954C4-B1B1-418A-93F6-C4B25C98B713"), Name.From("Maintainer"), true, null, new Uri("https://example.invalid/a.png"), null);

    private readonly TestDataSeeder _seed = new(fixture.DbContextFactory);

    private EFToolRepository Tools => new(fixture.DbContextFactory);

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private (ToolManagementSaga Tools, ToolMakerBanSaga Bans, ToolAccessSaga Directory) Site(ReadWatch? watch = null)
    {
        var factory = watch?.On(fixture) ?? fixture.DbContextFactory;
        var (tools, users, bans) = (new EFToolRepository(factory), new EFUserRepository(factory, new MemoryCache(new MemoryCacheOptions())), new EFToolMakerBanRepository(factory));
        var me = Mock.Of<ICurrentUserAccessor>(c => c.IsLoggedIn && c.User == Maintainer);
        var clock = Mock.Of<IDateTimeOffsetAccessor>(c => c.Now == Now);
        var reach = new ToolReach(tools, users);
        return (new ToolManagementSaga(tools, users, me, clock, Mock.Of<IMediator>(), new EFToolSecretReader(factory, Mock.Of<IToolSecretProtector>()), Mock.Of<IWebhookDeliveryClient>(), Options.Create(new CommunityToolsConfiguration()), bans, reach,
            new DiscordNames(Mock.Of<IBotClient>(), new MemoryCache(new MemoryCacheOptions()), NullLogger<DiscordNames>.Instance)), new ToolMakerBanSaga(bans, me, clock, users), new ToolAccessSaga(tools, users, me, clock, reach));
    }

    private async Task<Guid> SeedMakerAsync(string name)
    {
        var maker = await _seed.SeedUserAsync(name);
        await using var context = await fixture.DbContextFactory.CreateDbContextAsync();
        context.ExternalLogin.Add(new ExternalLoginEntity { LoginProvider = ToolReach.DiscordProvider, ExternalId = $"{maker:N}", UserId = maker });
        await context.SaveChangesAsync();
        return maker;
    }

    private async Task<Tool> SeedToolAsync(string name, Guid maker, ToolVisibility visibility = ToolVisibility.Private)
    {
        var tool = Tool.Rehydrate(Guid.NewGuid(), maker, Name.From(name), "Words about it", null, visibility, true, WebhookMode.None, null, Array.Empty<MixEnum>(), Now.AddDays(-90), null, null, null,
            new Uri("https://github.com/example/tool"), "example", Now, ToolKind.Integrated);
        await Tools.Save(tool);
        return tool;
    }

    [Theory]
    [Trait("Verifies", "REVIEW-004")]
    [Trait("Verifies", "TOOLDIR-002")]
    [InlineData(0, 3)]
    [InlineData(3, 10)]
    public async Task ThePageFindsTheQueueAmongAllToolsWithFewerStatementsThanTodays(int waiting, int others)
    {
        for (var i = 0; i < waiting; i++) await SeedToolAsync($"Waiting {i}", await SeedMakerAsync($"Maker {i}"), ToolVisibility.PendingApproval);
        for (var i = 0; i < others; i++) await SeedToolAsync($"Tool {i}", await SeedMakerAsync($"Another {i}"));
        var (now, today) = (new ReadWatch(), new ReadWatch());

        var all = await Site(now).Tools.Handle(new GetAllToolsQuery(), CancellationToken.None);
        await Site(now).Bans.Handle(new GetToolMakerBansQuery(), CancellationToken.None);
        var queue = await Site(today).Tools.Handle(new GetToolsAwaitingReviewQuery(), CancellationToken.None);
        await Site(today).Tools.Handle(new GetAllToolsQuery(), CancellationToken.None);
        await Site(today).Bans.Handle(new GetToolMakerBansQuery(), CancellationToken.None);
        var directory = await Site().Directory.Handle(new GetMyCommunityToolsQuery(), CancellationToken.None);

        Assert.True(now.Reads.Count < today.Reads.Count, $"{now.Reads.Count} statements, and {today.Reads.Count} for today's page");
        var found = all.Where(tool => tool.Visibility == ToolVisibility.PendingApproval).ToArray();
        Assert.Equal((waiting + others, waiting, waiting), (all.Count, found.Length, directory.AwaitingReview));
        Assert.Equal(queue.Select(tool => (tool.Id, tool.Name, tool.ConnectedPlayers)).Order(), found.Select(tool => (tool.Id, tool.Name, tool.ConnectedPlayers)).Order());
    }

    [Fact]
    [Trait("Verifies", "REVIEW-011")]
    [Trait("Verifies", "REVIEW-012")]
    [Trait("Verifies", "REVIEW-013")]
    public async Task ABannedMakersToolsReadNobodyOnThePageAndEverybodyAgainOnceItIsLifted()
    {
        var maker = await SeedMakerAsync("PEPPERJACK");
        await SeedToolAsync("Combo Radar", maker, ToolVisibility.Public);
        await SeedToolAsync("test", maker);
        await SeedToolAsync("Step Stats", await SeedMakerAsync("Kiri"));
        for (var i = 0; i < 3; i++) await Tools.SetShareWithAllTools(await _seed.SeedUserAsync($"Sharing {i}"), true, Now);
        async Task<string[]> Players() => (await Site().Tools.Handle(new GetAllToolsQuery(), CancellationToken.None)).OrderBy(tool => tool.Name).Select(tool => $"{tool.Name}, {tool.Visibility}: {tool.ConnectedPlayers}").ToArray();
        var before = await Players();

        await Site().Bans.Handle(new BanToolMakerCommand(maker, " Ads on the site "), CancellationToken.None);

        Assert.Equal(["Combo Radar, Public: 3", "Step Stats, Private: 3", "test, Private: 3"], before);
        Assert.Equal(["Combo Radar, Public: 0", "Step Stats, Private: 3", "test, Private: 0"], await Players());
        Assert.Equal([new ToolMakerBanRecord(maker, "PEPPERJACK", Now, "Ads on the site")], await Site().Bans.Handle(new GetToolMakerBansQuery(), CancellationToken.None));

        await Site().Bans.Handle(new LiftToolMakerBanCommand(maker), CancellationToken.None);

        Assert.Equal(before, await Players());
        Assert.Empty(await Site().Bans.Handle(new GetToolMakerBansQuery(), CancellationToken.None));
    }
}

using MediatR;
using ScoreTracker.ChartIntelligence.Infrastructure;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.PlayerProgress.Infrastructure;
using ScoreTracker.PlayerProgress.Infrastructure.Entities;
using ScoreTracker.Data.Repositories;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFTierListRepositoryTests : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;

    public EFTierListRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFTierListRepository BuildRepository() =>
        new(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()),
            new EFPhoenixRecordsRepository(_fixture.DbContextFactory,
                new MemoryCache(new MemoryCacheOptions()), new Mock<IChartRepository>().Object,
                new EFXXChartAttemptRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions())),
                Mock.Of<IMediator>(), Mock.Of<IPlayerStatsReader>(),
                new PeerScoreStore(_fixture.DbContextFactory)),
            new EFTitleRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions())));

    [Fact]
    public async Task SaveEntryAndGetAllEntriesRoundTripPreservesAllFields()
    {
        var chartId = Guid.NewGuid();
        var entry = new SongTierListEntry("PassCount", chartId, TierListCategory.Easy, Order: 5);

        await BuildRepository().SaveEntry(MixEnum.Phoenix, entry, CancellationToken.None);

        var entries = (await BuildRepository().GetAllEntries(MixEnum.Phoenix, "PassCount", CancellationToken.None)).ToList();

        Assert.Single(entries);
        Assert.Equal(chartId, entries[0].ChartId);
        Assert.Equal(TierListCategory.Easy, entries[0].Category);
        Assert.Equal(5, entries[0].Order);
        Assert.Equal("PassCount", (string)entries[0].TierListName);
    }

    [Fact]
    [Trait("Verifies", "CTIER-007")]
    public async Task SaveEntryUpdatesExistingRowForSameTierListNameAndChartId()
    {
        var chartId = Guid.NewGuid();
        var writer = BuildRepository();
        await writer.SaveEntry(MixEnum.Phoenix, new SongTierListEntry("PassCount", chartId, TierListCategory.Easy, 1),
            CancellationToken.None);
        await writer.SaveEntry(MixEnum.Phoenix, new SongTierListEntry("PassCount", chartId, TierListCategory.Hard, 9),
            CancellationToken.None);

        var entries = (await BuildRepository().GetAllEntries(MixEnum.Phoenix, "PassCount", CancellationToken.None)).ToList();

        Assert.Single(entries);
        Assert.Equal(TierListCategory.Hard, entries[0].Category);
        Assert.Equal(9, entries[0].Order);
    }

    [Fact]
    public async Task GetAllEntriesReturnsOnlyTheRequestedTierListName()
    {
        var chartA = Guid.NewGuid();
        var chartB = Guid.NewGuid();
        var writer = BuildRepository();
        await writer.SaveEntry(MixEnum.Phoenix, new SongTierListEntry("PassCount", chartA, TierListCategory.Easy, 1),
            CancellationToken.None);
        await writer.SaveEntry(MixEnum.Phoenix, new SongTierListEntry("Popularity", chartB, TierListCategory.Hard, 2),
            CancellationToken.None);

        var reader = BuildRepository();
        var passCount = (await reader.GetAllEntries(MixEnum.Phoenix, "PassCount", CancellationToken.None)).ToList();
        var popularity = (await reader.GetAllEntries(MixEnum.Phoenix, "Popularity", CancellationToken.None)).ToList();

        Assert.Single(passCount);
        Assert.Equal(chartA, passCount[0].ChartId);
        Assert.Single(popularity);
        Assert.Equal(chartB, popularity[0].ChartId);
    }

    [Fact]
    [Trait("Verifies", "CTIER-007")]
    public async Task SaveEntriesBulkHandlesMixedInsertsAndUpdatesInOnePass()
    {
        var existingChart = Guid.NewGuid();
        var newChart = Guid.NewGuid();
        var writer = BuildRepository();
        await writer.SaveEntry(MixEnum.Phoenix, new SongTierListEntry("PassCount", existingChart, TierListCategory.Easy, 1),
            CancellationToken.None);

        await writer.SaveEntries(MixEnum.Phoenix, new[]
        {
            new SongTierListEntry("PassCount", existingChart, TierListCategory.Hard, 5),
            new SongTierListEntry("PassCount", newChart, TierListCategory.Medium, 3)
        }, CancellationToken.None);

        var entries = (await BuildRepository().GetAllEntries(MixEnum.Phoenix, "PassCount", CancellationToken.None))
            .OrderBy(e => e.Order).ToList();

        Assert.Equal(2, entries.Count);
        Assert.Equal(newChart, entries[0].ChartId);
        Assert.Equal(TierListCategory.Medium, entries[0].Category);
        Assert.Equal(existingChart, entries[1].ChartId);
        Assert.Equal(TierListCategory.Hard, entries[1].Category);
    }

    [Fact]
    public async Task EntriesAreIsolatedPerMixForTheSameTierListAndChart()
    {
        var chartId = Guid.NewGuid();
        var writer = BuildRepository();
        await writer.SaveEntry(MixEnum.Phoenix, new SongTierListEntry("PassCount", chartId, TierListCategory.Easy, 1),
            CancellationToken.None);
        await writer.SaveEntry(MixEnum.Phoenix2, new SongTierListEntry("PassCount", chartId, TierListCategory.Hard, 2),
            CancellationToken.None);

        var reader = BuildRepository();
        var phoenix = (await reader.GetAllEntries(MixEnum.Phoenix, "PassCount", CancellationToken.None)).ToList();
        var phoenix2 = (await reader.GetAllEntries(MixEnum.Phoenix2, "PassCount", CancellationToken.None)).ToList();

        Assert.Single(phoenix);
        Assert.Equal(TierListCategory.Easy, phoenix[0].Category);
        Assert.Single(phoenix2);
        Assert.Equal(TierListCategory.Hard, phoenix2[0].Category);
    }

    [Fact]
    public async Task GetUsersOnLevelReturnsOnlyUsersAtTheRequestedHighestTitleLevel()
    {
        var userL15 = Guid.NewGuid();
        var userL16 = Guid.NewGuid();
        var userL17 = Guid.NewGuid();

        await using (var ctx = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            ctx.Set<UserHighestTitleEntity>().AddRange(
                new UserHighestTitleEntity { UserId = userL15, MixId = TestDataSeeder.PhoenixMixId, TitleName = "title15", Level = 15 },
                new UserHighestTitleEntity { UserId = userL16, MixId = TestDataSeeder.PhoenixMixId, TitleName = "title16", Level = 16 },
                new UserHighestTitleEntity { UserId = userL17, MixId = TestDataSeeder.PhoenixMixId, TitleName = "title17", Level = 17 });
            await ctx.SaveChangesAsync();
        }

        var atLevel16 = (await BuildRepository().GetUsersOnLevel(MixEnum.Phoenix, 16, CancellationToken.None)).ToList();

        Assert.Single(atLevel16);
        Assert.Contains(userL16, atLevel16);
    }

    [Fact]
    public async Task GetUsersOnLevelWithRequireActiveKeepsOnlyRecentlyActivePlayers()
    {
        var seeder = new TestDataSeeder(_fixture.DbContextFactory);
        var activeUser = await seeder.SeedUserAsync();
        var staleUser = await seeder.SeedUserAsync();
        var chartId = await seeder.SeedChartAsync();

        await using (var ctx = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            ctx.Set<UserHighestTitleEntity>().AddRange(
                new UserHighestTitleEntity { UserId = activeUser, MixId = TestDataSeeder.PhoenixMixId, TitleName = "t16a", Level = 16 },
                new UserHighestTitleEntity { UserId = staleUser, MixId = TestDataSeeder.PhoenixMixId, TitleName = "t16b", Level = 16 });
            ctx.Set<PhoenixRecordEntity>().AddRange(
                new PhoenixRecordEntity
                {
                    Id = Guid.NewGuid(), UserId = activeUser, ChartId = chartId,
                    MixId = TestDataSeeder.PhoenixMixId,
                    RecordedDate = DateTimeOffset.Now.AddDays(-1), Score = 900000, IsBroken = false
                },
                new PhoenixRecordEntity
                {
                    Id = Guid.NewGuid(), UserId = staleUser, ChartId = chartId,
                    MixId = TestDataSeeder.PhoenixMixId,
                    RecordedDate = DateTimeOffset.Now.AddDays(-365), Score = 900000, IsBroken = false
                });
            await ctx.SaveChangesAsync();
        }

        var result = (await BuildRepository().GetUsersOnLevel(MixEnum.Phoenix, 16, CancellationToken.None, requireActive: true))
            .ToList();

        Assert.Single(result);
        Assert.Contains(activeUser, result);
    }

    [Fact]
    [Trait("Verifies", "PMBTL-007")]
    public async Task SavePumbilityTierListsAndGetPumbilityTierListRoundTripPreservesAllFields()
    {
        var chartA = Guid.NewGuid();
        var chartB = Guid.NewGuid();
        var byPeerKey = new Dictionary<string, PumbilityTierListFolder>
        {
            ["*"] = new(new[]
            {
                new PumbilityTierListRecord(chartA, 8, TierListCategory.Overrated, 1),
                new PumbilityTierListRecord(chartB, 0, TierListCategory.Unrecorded, 0)
            }, 12),
            ["L17"] = new(new[] { new PumbilityTierListRecord(chartA, 3, TierListCategory.Medium, 0) }, 3)
        };

        await BuildRepository().SavePumbilityTierLists(MixEnum.Phoenix, ChartType.Single, 20, byPeerKey,
            CancellationToken.None);

        var community = await BuildRepository()
            .GetPumbilityTierList(MixEnum.Phoenix, ChartType.Single, 20, "*", CancellationToken.None);
        Assert.Equal(12, community.PeerCount);
        Assert.Equal(2, community.Entries.Count);
        var a = community.Entries.Single(e => e.ChartId == chartA);
        Assert.Equal(8, a.Appearances);
        Assert.Equal(TierListCategory.Overrated, a.Category);
        Assert.Equal(1, a.Order);

        var titled = await BuildRepository()
            .GetPumbilityTierList(MixEnum.Phoenix, ChartType.Single, 20, "L17", CancellationToken.None);
        Assert.Equal(3, titled.PeerCount);
        Assert.Single(titled.Entries);

        var unknown = await BuildRepository()
            .GetPumbilityTierList(MixEnum.Phoenix, ChartType.Single, 20, "L99", CancellationToken.None);
        Assert.Empty(unknown.Entries);
        Assert.Equal(0, unknown.PeerCount);
    }

    [Fact]
    [Trait("Verifies", "PMBTL-007")]
    public async Task SavePumbilityTierListsReplacesTheFolderWholesale()
    {
        var chartId = Guid.NewGuid();
        var writer = BuildRepository();
        await writer.SavePumbilityTierLists(MixEnum.Phoenix, ChartType.Double, 18,
            new Dictionary<string, PumbilityTierListFolder>
            {
                ["L15"] = new(new[] { new PumbilityTierListRecord(chartId, 5, TierListCategory.Easy, 0) }, 9)
            }, CancellationToken.None);
        await writer.SavePumbilityTierLists(MixEnum.Phoenix, ChartType.Double, 18,
            new Dictionary<string, PumbilityTierListFolder>
            {
                ["L16"] = new(new[] { new PumbilityTierListRecord(chartId, 2, TierListCategory.Hard, 0) }, 4)
            }, CancellationToken.None);

        var reader = BuildRepository();
        var stale = await reader.GetPumbilityTierList(MixEnum.Phoenix, ChartType.Double, 18, "L15",
            CancellationToken.None);
        Assert.Empty(stale.Entries);
        var fresh = await reader.GetPumbilityTierList(MixEnum.Phoenix, ChartType.Double, 18, "L16",
            CancellationToken.None);
        Assert.Equal(2, fresh.Entries.Single().Appearances);
    }

    [Fact]
    [Trait("Verifies", "PMBTL-013")]
    public async Task GetPumbilityTierListFoldersSkipsAllZeroFoldersAndOtherMixes()
    {
        var chartId = Guid.NewGuid();
        var writer = BuildRepository();
        await writer.SavePumbilityTierLists(MixEnum.Phoenix, ChartType.Single, 20,
            new Dictionary<string, PumbilityTierListFolder>
            {
                ["L17"] = new(new[] { new PumbilityTierListRecord(chartId, 4, TierListCategory.Medium, 0) }, 7)
            }, CancellationToken.None);
        await writer.SavePumbilityTierLists(MixEnum.Phoenix, ChartType.Single, 21,
            new Dictionary<string, PumbilityTierListFolder>
            {
                ["L17"] = new(new[] { new PumbilityTierListRecord(chartId, 0, TierListCategory.Unrecorded, 0) }, 7)
            }, CancellationToken.None);
        await writer.SavePumbilityTierLists(MixEnum.Phoenix2, ChartType.Single, 22,
            new Dictionary<string, PumbilityTierListFolder>
            {
                ["L17"] = new(new[] { new PumbilityTierListRecord(chartId, 6, TierListCategory.Easy, 0) }, 5)
            }, CancellationToken.None);

        var folders = (await BuildRepository()
                .GetPumbilityTierListFolders(MixEnum.Phoenix, "L17", CancellationToken.None))
            .ToList();

        Assert.Single(folders);
        Assert.Equal((ChartType.Single, 20), folders[0]);
    }
}

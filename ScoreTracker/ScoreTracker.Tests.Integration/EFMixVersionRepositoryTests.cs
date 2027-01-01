using Microsoft.EntityFrameworkCore;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFMixVersionRepositoryTests : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;

    public EFMixVersionRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(_fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFMixVersionRepository BuildRepository(ChartCatalogKeeper? keeper = null) =>
        new(_fixture.DbContextFactory, keeper ?? CatalogOn.Keeper(_fixture.DbContextFactory));

    [Fact]
    [Trait("Verifies", "VERSION-001")]
    public async Task GetVersionsReturnsTheMixesPatchesInReleaseOrder()
    {
        await _seed.SeedMixVersionAsync(TestDataSeeder.PhoenixMixId, "2.00.0", new DateOnly(2024, 5, 27), 100);
        await _seed.SeedMixVersionAsync(TestDataSeeder.PhoenixMixId, "1.00.0", new DateOnly(2023, 7, 4), 10);
        await _seed.SeedMixVersionAsync(TestDataSeeder.PhoenixMixId, "1.01.0", null, 20);

        var versions = await BuildRepository().GetVersions(MixEnum.Phoenix);

        Assert.Equal(new[] { "1.00.0", "1.01.0", "2.00.0" }, versions.Select(v => v.Version));
        Assert.Equal(new DateOnly(2023, 7, 4), versions[0].ReleaseDate);
        Assert.Null(versions[1].ReleaseDate);
        Assert.All(versions, v => Assert.Equal(MixEnum.Phoenix, v.Mix));
    }

    [Fact]
    [Trait("Verifies", "VERSION-001")]
    public async Task GetVersionsReadsOneMixOnly()
    {
        await _seed.SeedMixVersionAsync(TestDataSeeder.PhoenixMixId, "1.00.0", new DateOnly(2023, 7, 4), 10);
        await _seed.SeedMixVersionAsync(TestDataSeeder.Phoenix2MixId, "1.00.0", new DateOnly(2026, 7, 9), 10);
        await _seed.SeedMixVersionAsync(TestDataSeeder.Phoenix2MixId, "1.01.0", new DateOnly(2026, 9, 3), 20);

        var phoenix2 = await BuildRepository().GetVersions(MixEnum.Phoenix2);

        Assert.Equal(new[] { "1.00.0", "1.01.0" }, phoenix2.Select(v => v.Version));
        Assert.Equal(new DateOnly(2026, 7, 9), phoenix2[0].ReleaseDate);
    }

    [Fact]
    [Trait("Verifies", "BULKADD-010")]
    [Trait("Verifies", "VERSION-001")]
    public async Task CreateAppendsAtTheEndOfTheOrder()
    {
        await _seed.SeedMixVersionAsync(TestDataSeeder.Phoenix2MixId, "1.00.0", new DateOnly(2026, 7, 9), 10);

        var id = await BuildRepository().Create(MixEnum.Phoenix2, " 1.01.0 ", new DateOnly(2026, 9, 3));

        var versions = await BuildRepository().GetVersions(MixEnum.Phoenix2);
        Assert.Equal(new[] { "1.00.0", "1.01.0" }, versions.Select(v => v.Version));
        Assert.Equal(20, versions[1].SortOrder);
        Assert.Equal(new DateOnly(2026, 9, 3), versions[1].ReleaseDate);
        await using var ctx = await _fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Equal("1.01.0", (await ctx.Set<MixVersionEntity>().SingleAsync(v => v.Id == id)).Name);
    }

    [Fact]
    [Trait("Verifies", "VERSION-001")]
    public async Task CreateOnAnEmptyMixStartsTheOrder()
    {
        await _seed.EnsureMixAsync(TestDataSeeder.Phoenix2MixId);

        await BuildRepository().Create(MixEnum.Phoenix2, "1.00.0", null);

        var versions = await BuildRepository().GetVersions(MixEnum.Phoenix2);
        Assert.Single(versions);
        Assert.Equal(10, versions[0].SortOrder);
    }

    [Fact]
    [Trait("Verifies", "BULKADD-010")]
    public async Task CreateReturnsTheExistingRowForANameTheMixAlreadyHas()
    {
        var existing = await _seed.SeedMixVersionAsync(TestDataSeeder.Phoenix2MixId, "1.01.0", new DateOnly(2026, 9, 3), 20);

        var id = await BuildRepository().Create(MixEnum.Phoenix2, "1.01.0", new DateOnly(2026, 9, 4));

        Assert.Equal(existing, id);
        await using var ctx = await _fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Equal(1, await ctx.Set<MixVersionEntity>().CountAsync(v => v.MixId == TestDataSeeder.Phoenix2MixId));
    }

    [Fact]
    [Trait("Verifies", "VERSION-012")]
    public async Task AVersionThatWasAddedShowsFromTheNextRead()
    {
        await _seed.SeedMixVersionAsync(TestDataSeeder.Phoenix2MixId, "1.00.0", new DateOnly(2026, 7, 9), 10);
        var repository = BuildRepository();
        Assert.Single(await repository.GetVersions(MixEnum.Phoenix2));

        await repository.Create(MixEnum.Phoenix2, "1.01.0", new DateOnly(2026, 9, 3));

        Assert.Equal(2, (await repository.GetVersions(MixEnum.Phoenix2)).Count);
    }

    [Fact]
    [Trait("Verifies", "VERSION-012")]
    [Trait("Verifies", "CATALOG-013")]
    public async Task ClearCacheMakesTheListOfVersionsAgain()
    {
        var keeper = CatalogOn.Keeper(_fixture.DbContextFactory);
        var repository = BuildRepository(keeper);
        await _seed.SeedMixVersionAsync(TestDataSeeder.Phoenix2MixId, "1.00.0", new DateOnly(2026, 7, 9), 10);
        Assert.Single(await repository.GetVersions(MixEnum.Phoenix2));
        await _seed.SeedMixVersionAsync(TestDataSeeder.Phoenix2MixId, "1.01.0", new DateOnly(2026, 9, 3), 20);
        Assert.Single(await repository.GetVersions(MixEnum.Phoenix2));

        CatalogOn.Charts(_fixture.DbContextFactory, keeper).ClearCache();

        Assert.Equal(2, (await repository.GetVersions(MixEnum.Phoenix2)).Count);
    }
}

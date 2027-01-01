using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFExternalChartAliasRepositoryTests : IAsyncLifetime
{
    private const string Source = "PiuCenter";
    private static readonly DateTimeOffset Checked = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly SqlServerFixture _fixture;

    public EFExternalChartAliasRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private static ExternalChartAlias Alias(string key, Guid? chart, ExternalAliasStatus status = ExternalAliasStatus.Auto)
    {
        return new ExternalChartAlias(key, chart, status, Checked);
    }

    [Fact]
    [Trait("Verifies", "CPAGE-012")]
    public async Task AChartsNameIsTheFirstOneFoundForItAndNoneWhenItWasNotFound()
    {
        var seeder = new TestDataSeeder(_fixture.DbContextFactory);
        var (twice, missing, unknown) = (await seeder.SeedChartAsync(), await seeder.SeedChartAsync(), await seeder.SeedChartAsync());
        var repository = new EFExternalChartAliasRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));
        await repository.SaveAliases(Source, new[]
        {
            Alias("Conflict_S20_b", twice), Alias("Conflict_S20_a", twice, ExternalAliasStatus.Manual),
            Alias("Conflict_S20", twice, ExternalAliasStatus.NotFound), Alias("Gone_D21", missing, ExternalAliasStatus.NotFound),
            Alias("Nobody_S1", null)
        });
        await repository.SaveAliases("Elsewhere", new[] { Alias("elsewhere", unknown) });

        Assert.Equal(Alias("Conflict_S20_a", twice, ExternalAliasStatus.Manual), await repository.GetAliasForChart(Source, twice));
        Assert.Null(await repository.GetAliasForChart(Source, missing));
        Assert.Null(await repository.GetAliasForChart(Source, unknown));
    }

    [Fact]
    [Trait("Verifies", "CPAGE-012")]
    public async Task TheNamesAreReadOnceForEveryChartAndACrawlOrTheMaintainerGivesTheNewOneFromTheNextRead()
    {
        var seeder = new TestDataSeeder(_fixture.DbContextFactory);
        var (one, other) = (await seeder.SeedChartAsync(), await seeder.SeedChartAsync());
        var watch = new ReadWatch();
        var repository = new EFExternalChartAliasRepository(watch.On(_fixture), new MemoryCache(new MemoryCacheOptions()));
        Assert.Null(await repository.GetAliasForChart(Source, one));
        watch.Reads.Clear();
        Assert.Null(await repository.GetAliasForChart(Source, other));
        Assert.Empty(watch.Reads);

        await repository.SaveAliases(Source, new[] { Alias("One_S20", one) });
        Assert.Equal("One_S20", (await repository.GetAliasForChart(Source, one))!.ExternalKey);
        await repository.ResolveAlias(Source, "Other_S21", other, Checked);
        Assert.Equal("Other_S21", (await repository.GetAliasForChart(Source, other))!.ExternalKey);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-005")]
    public async Task ANameWaitsWhileItHasNoChart()
    {
        var chart = await new TestDataSeeder(_fixture.DbContextFactory).SeedChartAsync();
        var repository = new EFExternalChartAliasRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));
        await repository.SaveAliases(Source, new[] { Alias("Bound_S20", chart), Alias("Nobody_S1", null), Alias("Nobody_S2", null, ExternalAliasStatus.NotFound) });
        await repository.SaveAliases("Elsewhere", new[] { Alias("elsewhere", null) });

        Assert.Equal(2, await repository.CountUnresolved(Source));
    }
}

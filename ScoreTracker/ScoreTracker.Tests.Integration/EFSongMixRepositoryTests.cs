using Microsoft.EntityFrameworkCore;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFSongMixRepositoryTests : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;

    public EFSongMixRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(_fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Verifies", "BULKADD-011")]
    [Trait("Verifies", "CHANNEL-004")]
    public async Task SetChannelInsertsTheRowForTheSongOnThatMix()
    {
        var chartId = await _seed.SeedPhoenixChartAsync();
        var songId = await SongOf(chartId);

        await Channels().SetChannel(MixEnum.Phoenix, songId, Channel.KPop);

        await using var db = await _fixture.DbContextFactory.CreateDbContextAsync();
        var rows = await db.Set<SongMixEntity>().Where(r => r.SongId == songId).ToListAsync();
        var row = Assert.Single(rows);
        Assert.Equal(TestDataSeeder.PhoenixMixId, row.MixId);
        Assert.Equal("KPop", row.Channel);
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-004")]
    public async Task SetChannelOverwritesRatherThanDuplicating()
    {
        var chartId = await _seed.SeedPhoenixChartAsync();
        var songId = await SongOf(chartId);
        var repository = Channels();

        await repository.SetChannel(MixEnum.Phoenix, songId, Channel.JMusic);
        await repository.SetChannel(MixEnum.Phoenix, songId, Channel.WorldMusic);

        await using var db = await _fixture.DbContextFactory.CreateDbContextAsync();
        var row = Assert.Single(await db.Set<SongMixEntity>().Where(r => r.SongId == songId).ToListAsync());
        Assert.Equal("WorldMusic", row.Channel);
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-005")]
    public async Task TheChartDictionaryCarriesTheChannelOfTheMixInView()
    {
        var chartId = await _seed.SeedPhoenixChartAsync();
        var songId = await SongOf(chartId);
        var keeper = CatalogOn.Keeper(_fixture.DbContextFactory);
        var charts = CatalogOn.Charts(_fixture.DbContextFactory, keeper);
        var songMixes = Channels(keeper);

        Assert.Null((await charts.GetChart(MixEnum.Phoenix, chartId)).Song.Channel);

        await songMixes.SetChannel(MixEnum.Phoenix, songId, Channel.Xross);

        Assert.Equal(Channel.Xross, (await charts.GetChart(MixEnum.Phoenix, chartId)).Song.Channel);
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-002")]
    public async Task AHandWrittenRowIsCaseInsensitiveAndAnUnknownSpellingReadsAsNoChannel()
    {
        var oddCase = await _seed.SeedPhoenixChartAsync();
        var displayName = await _seed.SeedPhoenixChartAsync(16);
        var oddCaseSong = await SongOf(oddCase);
        var displayNameSong = await SongOf(displayName);
        await using (var db = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            db.Set<SongMixEntity>().Add(new SongMixEntity
                { SongId = oddCaseSong, MixId = TestDataSeeder.PhoenixMixId, Channel = "kpop" });
            db.Set<SongMixEntity>().Add(new SongMixEntity
                { SongId = displayNameSong, MixId = TestDataSeeder.PhoenixMixId, Channel = "K-Pop" });
            await db.SaveChangesAsync();
        }

        var charts = CatalogOn.Charts(_fixture.DbContextFactory);

        Assert.Equal(Channel.KPop, (await charts.GetChart(MixEnum.Phoenix, oddCase)).Song.Channel);
        Assert.Null((await charts.GetChart(MixEnum.Phoenix, displayName)).Song.Channel);
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-002")]
    public async Task AMixWithNoRowForTheSongReadsNoChannel()
    {
        await _seed.EnsureMixAsync(TestDataSeeder.Phoenix2MixId);
        var chartId = await _seed.SeedPhoenixChartAsync();
        var songId = await SongOf(chartId);
        await using (var db = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            db.ChartMix.Add(new Data.Persistence.Entities.ChartMixEntity
                { Id = Guid.NewGuid(), ChartId = chartId, MixId = TestDataSeeder.Phoenix2MixId, Level = 15 });
            await db.SaveChangesAsync();
        }

        await Channels().SetChannel(MixEnum.Phoenix, songId, Channel.JMusic);
        var charts = CatalogOn.Charts(_fixture.DbContextFactory);

        Assert.Equal(Channel.JMusic, (await charts.GetChart(MixEnum.Phoenix, chartId)).Song.Channel);
        Assert.Null((await charts.GetChart(MixEnum.Phoenix2, chartId)).Song.Channel);
    }

    private EFSongMixRepository Channels(ChartCatalogKeeper? keeper = null) =>
        new(_fixture.DbContextFactory, keeper ?? CatalogOn.Keeper(_fixture.DbContextFactory));

    private async Task<Guid> SongOf(Guid chartId)
    {
        await using var db = await _fixture.DbContextFactory.CreateDbContextAsync();
        return await db.Chart.Where(c => c.Id == chartId).Select(c => c.SongId).SingleAsync();
    }
}

using Microsoft.Extensions.Logging;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class ChartCatalogReaderTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private static readonly Guid NotKnownYet = Guid.NewGuid();

    private readonly List<object> _rows = [];
    private readonly TestDataSeeder _seed = new(fixture.DbContextFactory);

    public Task InitializeAsync() => fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task OnlyARowThatCantBeReadIsMissingAndTheLogNamesIt()
    {
        foreach (var mix in new[] { MixEnum.Phoenix, MixEnum.XX, MixEnum.Prime }) await _seed.EnsureMixAsync(MixIds.For(mix));
        var versionNotKnownYet = await _seed.SeedMixVersionAsync(NotKnownYet, "1.00.0");
        var song = Song();
        var good = Chart(song);
        Place(good, MixEnum.Phoenix, 18);
        Place(good, MixEnum.XX, 17);
        var ofAVersionToCome = Chart(song);
        Place(ofAVersionToCome, MixEnum.Phoenix, 19, row => row.AddedInVersionId = versionNotKnownYet);
        Guid[] songs =
        [
            Song(row => row.MinBpm = 0), Song(row => (row.MinBpm, row.MaxBpm) = (200, 100)), Song(row => row.Name = ""), Song(row => row.Artist = ""),
            Song(row => row.ImagePath = ""), Song(row => row.ImagePath = "songs/slam.png"), Song(row => row.Type = "Mashup")
        ];
        foreach (var bad in songs) Place(Chart(bad), MixEnum.Phoenix, 20);
        var withoutAChart = Song(row => row.MinBpm = 0);
        Guid[] charts =
        [
            Chart(song, row => row.Type = "Triple"), Chart(song, row => row.StepArtist = ""), Chart(song, row => row.OriginalMixId = NotKnownYet)
        ];
        foreach (var bad in charts) Place(bad, MixEnum.Phoenix, 20);
        var offTheScale = Chart(song);
        Place(offTheScale, MixEnum.Prime, 12);
        var twice = Chart(song);
        Place(twice, MixEnum.XX, 16);
        var (first, second) = (new Guid("00000000-0000-0000-0000-000000000001"), new Guid("00000000-0000-0000-0000-000000000002"));
        Place(twice, MixEnum.Phoenix, 22, row => row.Id = second);
        Place(twice, MixEnum.Phoenix, 21, row => row.Id = first);
        Guid[] places = [Place(offTheScale, MixEnum.Phoenix, 0), Place(offTheScale, MixEnum.XX, 30), second];
        await Plant();

        for (var read = 0; read < 2; read++)
        {
            var log = new Written();

            var catalog = await new ChartCatalogReader(fixture.DbContextFactory, log).Read();

            Assert.Equal(new[] { good, ofAVersionToCome, offTheScale, twice }.Order(), catalog.Charts.Select(chart => chart.Id).Order());
            Assert.Equal([(MixEnum.XX, 17), (MixEnum.Phoenix, 18)], On(catalog, good));
            Assert.Equal([(MixEnum.Phoenix, 19)], On(catalog, ofAVersionToCome));
            Assert.Null(catalog.Find(ofAVersionToCome)!.In(MixEnum.Phoenix)!.AddedIn);
            Assert.Equal([(MixEnum.Prime, 12)], On(catalog, offTheScale));
            Assert.Equal(new ChartHome(MixEnum.Prime, 12), catalog.Find(offTheScale)!.In(MixEnum.Prime)!.Home);
            Assert.Equal([(MixEnum.XX, 16), (MixEnum.Phoenix, 21)], On(catalog, twice));

            Guid[] leftOut = [.. songs, withoutAChart, .. charts, .. places];
            Assert.All(leftOut, id => Assert.Single(log.Errors, line => line.Contains(id.ToString())));
            Assert.Equal(leftOut.Length, log.Errors.Count);
        }
    }

    private static IEnumerable<(MixEnum, int)> On(ChartCatalog catalog, Guid chart)
    {
        return catalog.Find(chart)!.On.Select(on => (on.Mix, (int)on.Level));
    }

    private Guid Song(Action<SongEntity>? spoil = null)
    {
        var row = new SongEntity { Id = Guid.NewGuid(), Name = "Slam", ImagePath = "https://example.invalid/slam.png", Artist = "Novasonic", MinBpm = 170, MaxBpm = 170 };
        spoil?.Invoke(row);
        _rows.Add(row);
        return row.Id;
    }

    private Guid Chart(Guid song, Action<ChartEntity>? spoil = null)
    {
        var row = new ChartEntity { Id = Guid.NewGuid(), SongId = song, OriginalMixId = MixIds.Phoenix, Level = 18, Type = "Single" };
        spoil?.Invoke(row);
        _rows.Add(row);
        return row.Id;
    }

    private Guid Place(Guid chart, MixEnum mix, int level, Action<ChartMixEntity>? spoil = null)
    {
        var row = new ChartMixEntity { Id = Guid.NewGuid(), ChartId = chart, MixId = MixIds.For(mix), Level = level };
        spoil?.Invoke(row);
        _rows.Add(row);
        return row.Id;
    }

    private async Task Plant()
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        database.AddRange(_rows);
        await database.SaveChangesAsync();
    }

    private sealed class Written : ILogger<ChartCatalogReader>
    {
        public List<string> Errors { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Error) Errors.Add(formatter(state, exception));
        }
    }
}

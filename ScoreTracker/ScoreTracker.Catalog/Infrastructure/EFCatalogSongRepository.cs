using Microsoft.EntityFrameworkCore;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Infrastructure;

internal sealed class EFCatalogSongRepository(IDbContextFactory<ChartAttemptDbContext> factory) : ICatalogSongRepository
{
    private const string Korean = "ko-KR";

    public async Task<SongCatalog> GetAll(CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var songs = await database.Song.Select(song => new { song.Id, song.Name, song.Artist }).ToArrayAsync(cancellationToken);
        var names = await database.Set<SongNameLanguageEntity>().Where(name => name.CultureCode == Korean).Select(name => new { name.EnglishSongName, name.SongName }).ToArrayAsync(cancellationToken);
        var charts = (await (from place in database.ChartMix
            join chart in database.Chart on place.ChartId equals chart.Id
            select new { chart.SongId, chart.Id, place.MixId, chart.Type, place.Level, place.IsGhost }).ToArrayAsync(cancellationToken)).ToLookup(chart => chart.SongId);
        return new SongCatalog(songs.Select(song => new CatalogSong(song.Id, song.Name, song.Artist, charts[song.Id].Where(chart => MixIds.IsKnown(chart.MixId))
                .Select(chart => new CatalogChart(chart.Id, MixIds.ToEnum(chart.MixId), new UpdateChart(Enum.Parse<ChartType>(chart.Type), chart.Level), chart.IsGhost)).ToArray())).ToArray(),
            names.Select(name => (name.EnglishSongName, name.SongName)).ToArray());
    }
}

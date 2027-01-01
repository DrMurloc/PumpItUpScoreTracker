using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Infrastructure;

internal sealed class ChartCatalogReader(IDbContextFactory<ChartAttemptDbContext> factory,
    ILogger<ChartCatalogReader> logger)
{
    public async Task<ChartCatalog> Read()
    {
        await using var database = await factory.CreateDbContextAsync();
        var placements = (await database.ChartMix.AsNoTracking().OrderBy(row => row.Id).ToArrayAsync())
            .Where(row => MixIds.IsKnown(row.MixId)).ToLookup(row => row.ChartId);
        var charts = await database.Chart.AsNoTracking().OrderBy(row => row.Id).ToArrayAsync();
        var channels = await database.Set<SongMixEntity>().AsNoTracking().ToArrayAsync();
        var songs = Readable(await database.Song.AsNoTracking().ToArrayAsync(), row => $"song {row.Id}",
            row => (row.Id, Song: SongOf(row))).ToDictionary(row => row.Id, row => row.Song);
        var versions = (await database.Set<MixVersionEntity>().AsNoTracking()
                .OrderBy(row => row.SortOrder).ThenBy(row => row.Name).ToArrayAsync())
            .Where(row => MixIds.IsKnown(row.MixId))
            .ToDictionary(row => row.Id,
                row => new VersionStamp(MixIds.ToEnum(row.MixId), row.Name, row.ReleaseDate, row.SortOrder));
        var songsOnMixes = channels.Where(row => songs.ContainsKey(row.SongId)).ToDictionary(
            row => (row.SongId, row.MixId), row => songs[row.SongId] with
            {
                Channel = ChannelHelperMethods.TryParse(row.Channel, out var channel) ? channel : null
            });

        var lineages = Readable(
            charts.Where(chart => placements.Contains(chart.Id) && songs.ContainsKey(chart.SongId)),
            chart => $"chart {chart.Id}", LineageOf);
        return new ChartCatalog(lineages.Where(chart => chart.On.Count > 0).ToArray(), versions.Values);

        ChartLineage LineageOf(ChartEntity chart)
        {
            var (originalMix, type) = (MixIds.ToEnum(chart.OriginalMixId), Enum.Parse<ChartType>(chart.Type));
            Name? stepArtist = chart.StepArtist;
            var taken = new HashSet<MixEnum>();
            var places = Readable(placements[chart.Id],
                row => $"chart {chart.Id} on {MixIds.ToEnum(row.MixId)}, row {row.Id}", row =>
                {
                    var place = PlaceOf(row);
                    if (!taken.Add(place.Mix)) throw new InvalidOperationException("The chart is on that mix already.");
                    return (Row: row, Place: place);
                }).OrderBy(on => on.Place.Mix.DisplayOrder()).ToArray();
            var origin = places.FirstOrDefault(on => on.Place.Mix == originalMix);
            var home = places.FirstOrDefault(on => on.Place.Mix == ChartHome.DefaultMix).Place
                       ?? origin.Place ?? places.LastOrDefault().Place;
            return new ChartLineage(chart.SongId, places.Select(on => new Chart(chart.Id, originalMix,
                songsOnMixes.GetValueOrDefault((chart.SongId, on.Row.MixId)) ?? songs[chart.SongId], type,
                on.Place.Level, on.Place.Mix, stepArtist, on.Row.NoteCount, on.Place.Slot, chart.PlayerCount,
                VersionOf(on.Row), VersionOf(origin.Row), on.Row.IsGhost, home)).ToArray());
        }

        VersionStamp? VersionOf(ChartMixEntity? row)
        {
            return row?.AddedInVersionId is { } id ? versions.GetValueOrDefault(id) : null;
        }
    }

    private IEnumerable<T> Readable<TRow, T>(IEnumerable<TRow> rows, Func<TRow, string> name, Func<TRow, T> read)
    {
        foreach (var row in rows)
        {
            T made;
            try
            {
                made = read(row);
            }
            catch (Exception e)
            {
                logger.LogError("Left out of the catalog: {Row}. {Reason}", name(row), e.Message);
                continue;
            }

            yield return made;
        }
    }

    private static Song SongOf(SongEntity row)
    {
        return new Song(row.Name, Enum.Parse<SongType>(row.Type), new Uri(row.ImagePath), row.Duration,
            row.Artist ?? "Unknown", Bpm.From(row.MinBpm, row.MaxBpm));
    }

    private static ChartHome PlaceOf(ChartMixEntity row)
    {
        return new ChartHome(MixIds.ToEnum(row.MixId), row.Level,
            LegacySlotHelperMethods.ToNullableLegacySlot(row.LegacySlot));
    }
}

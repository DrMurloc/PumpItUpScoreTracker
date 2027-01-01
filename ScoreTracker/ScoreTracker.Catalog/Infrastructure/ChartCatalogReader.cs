using Microsoft.EntityFrameworkCore;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Infrastructure;

internal sealed class ChartCatalogReader(IDbContextFactory<ChartAttemptDbContext> factory)
{
    public async Task<ChartCatalog> Read()
    {
        await using var database = await factory.CreateDbContextAsync();
        var placements = (await database.ChartMix.AsNoTracking().ToArrayAsync())
            .Where(row => MixIds.IsKnown(row.MixId)).ToLookup(row => row.ChartId);
        var charts = await database.Chart.AsNoTracking().OrderBy(row => row.Id).ToArrayAsync();
        var channels = await database.Set<SongMixEntity>().AsNoTracking().ToArrayAsync();
        var songs = (await database.Song.AsNoTracking().ToArrayAsync()).ToDictionary(row => row.Id, SongOf);
        var versions = (await database.Set<MixVersionEntity>().AsNoTracking()
                .OrderBy(row => row.SortOrder).ThenBy(row => row.Name).ToArrayAsync())
            .Where(row => MixIds.IsKnown(row.MixId))
            .ToDictionary(row => row.Id,
                row => new VersionStamp(MixIds.ToEnum(row.MixId), row.Name, row.ReleaseDate, row.SortOrder));
        var songsOnMixes = channels.ToDictionary(row => (row.SongId, row.MixId), row => songs[row.SongId] with
        {
            Channel = ChannelHelperMethods.TryParse(row.Channel, out var channel) ? channel : null
        });

        return new ChartCatalog(charts.Where(chart => placements.Contains(chart.Id)).Select(Lineage).ToArray(),
            versions.Values);

        ChartLineage Lineage(ChartEntity chart)
        {
            var on = placements[chart.Id].OrderBy(row => MixIds.ToEnum(row.MixId).DisplayOrder()).ToArray();
            var origin = on.FirstOrDefault(row => row.MixId == chart.OriginalMixId);
            var home = HomeOf(on.FirstOrDefault(row => row.MixId == MixIds.For(ChartHome.DefaultMix)) ?? origin ?? on[^1]);
            var (originalMix, type) = (MixIds.ToEnum(chart.OriginalMixId), Enum.Parse<ChartType>(chart.Type));
            Name? stepArtist = chart.StepArtist;
            return new ChartLineage(chart.SongId, on.Select(row => new Chart(chart.Id, originalMix,
                songsOnMixes.GetValueOrDefault((chart.SongId, row.MixId)) ?? songs[chart.SongId], type, row.Level,
                MixIds.ToEnum(row.MixId), stepArtist, row.NoteCount,
                LegacySlotHelperMethods.ToNullableLegacySlot(row.LegacySlot), chart.PlayerCount, VersionOf(row),
                VersionOf(origin), row.IsGhost, home)).ToArray());
        }

        VersionStamp? VersionOf(ChartMixEntity? row)
        {
            return row?.AddedInVersionId is { } id ? versions[id] : null;
        }
    }

    private static Song SongOf(SongEntity row)
    {
        return new Song(row.Name, Enum.Parse<SongType>(row.Type), new Uri(row.ImagePath), row.Duration,
            row.Artist ?? "Unknown", Bpm.From(row.MinBpm, row.MaxBpm));
    }

    private static ChartHome HomeOf(ChartMixEntity row)
    {
        return new ChartHome(MixIds.ToEnum(row.MixId), row.Level,
            LegacySlotHelperMethods.ToNullableLegacySlot(row.LegacySlot));
    }
}

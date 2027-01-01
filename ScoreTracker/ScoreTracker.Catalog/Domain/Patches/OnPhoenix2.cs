using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Domain.Patches;

internal sealed class OnPhoenix2(ChartCatalog catalog)
{
    private readonly IReadOnlyDictionary<Guid, Chart> _charts = catalog.In(MixEnum.Phoenix2);
    private readonly ILookup<string, UpdateChart> _songs = catalog.In(MixEnum.Phoenix2).Values.Where(chart => !chart.IsGhost).ToLookup(chart => SongKey.Of(chart.Song.Name), chart => new UpdateChart(chart.Type, chart.Level));

    public bool Has(KeptSong kept)
    {
        var song = kept.Song;
        if (kept.IsIn) return true;
        if (song.IsOfRiseMix) return song.Charts.Count > 0 && song.Disagreements.Count == 0 && song.Charts.All(chart => _charts.ContainsKey(chart.Joins!.Value));
        var there = _songs[SongKey.Of(song.Name)];
        return song.Standing == PatchStanding.IsPartlyIn ? song.Charts.All(chart => there.Contains(chart.Chart)) : there.Any();
    }
}

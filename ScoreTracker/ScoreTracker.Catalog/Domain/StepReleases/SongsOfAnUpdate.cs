using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Domain.StepReleases;

internal sealed class SongsOfAnUpdate
{
    private readonly ILookup<string, (string Version, int Charts)> _songs;

    public SongsOfAnUpdate(ChartCatalog catalog)
    {
        _songs = catalog.In(MixEnum.Phoenix2).Values.Where(chart => chart is { IsGhost: false, AddedIn: { } version } && PatchNumber.Of(version.Version) != null).GroupBy(chart => (chart.Song.Name, chart.Song.Artist))
            .ToLookup(song => SongKey.Of(song.Key.Name), song => (song.Select(chart => chart.AddedIn!.Version).MinBy(PatchNumber.Of)!, song.Count(chart => chart.Type is ChartType.Single or ChartType.Double)));
    }

    public StepFilesRecord Among(IReadOnlyList<string> names)
    {
        var known = names.Select(name => (Name: name, Song: Find(name))).ToArray();
        return new StepFilesRecord(Newest(names), names.Count, known.Sum(each => each.Song?.Charts ?? 0), known.Where(each => each.Song == null).Select(each => each.Name).ToArray());
    }

    public string? Newest(IEnumerable<string> names) => names.Select(Find).Select(song => song?.Version).OfType<string>().MaxBy(PatchNumber.Of)?.TrimStart('v');

    private (string Version, int Charts)? Find(string name) => _songs[SongKey.Of(name)].Select(song => ((string Version, int Charts)?)song).MaxBy(song => PatchNumber.Of(song!.Value.Version));
}

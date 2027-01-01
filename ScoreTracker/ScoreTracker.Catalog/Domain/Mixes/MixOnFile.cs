using ScoreTracker.Catalog.Domain.Songs;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Domain.Mixes;

internal sealed record SongOnFile(Guid Id, IReadOnlyList<Chart> Charts)
{
    public Song Song => Charts[0].Song;
}

internal sealed record UpdateOnFile(VersionStamp Name, IReadOnlyList<SongOnFile> Songs)
{
    public int Charts => Songs.Sum(song => song.Charts.Count);
}

internal sealed class MixOnFile
{
    private readonly ChartCatalog _catalog;
    private readonly SongIndex _songs;

    public MixOnFile(ChartCatalog catalog, SongIndex songs, MixEnum mix)
    {
        (_catalog, _songs, Mix) = (catalog, songs, mix);
        Charts = catalog.In(mix).Values.Where(chart => !chart.IsGhost).ToArray();
        Songs = BySong(Charts);
        Updates = Charts.Where(chart => chart.AddedIn != null).GroupBy(chart => chart.AddedIn!).OrderBy(update => update.Key.SortOrder)
            .Select(update => new UpdateOnFile(update.Key, BySong(update))).ToArray();
    }

    public MixEnum Mix { get; }

    public IReadOnlyList<Chart> Charts { get; }

    public IReadOnlyList<SongOnFile> Songs { get; }

    public IReadOnlyList<UpdateOnFile> Updates { get; }

    public IEnumerable<SongOnFile> NewSongs => Songs.Where(song => _songs.CameWith(song.Id).Mix == Mix);

    public bool IsNewWith(SongOnFile song, VersionStamp update)
    {
        return _songs.CameWith(song.Id) == (Mix, update);
    }

    public bool WasNeverSeenBefore(Chart chart)
    {
        return _catalog.Find(chart.Id)!.On.First(on => !on.IsGhost).Mix == Mix;
    }

    private SongOnFile[] BySong(IEnumerable<Chart> charts)
    {
        return charts.GroupBy(chart => _catalog.Find(chart.Id)!.SongId).Select(song => new SongOnFile(song.Key, song.InTheSongsOrder(chart => chart).ToArray())).ToArray();
    }
}

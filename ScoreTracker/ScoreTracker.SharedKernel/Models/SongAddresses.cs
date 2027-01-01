using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.SharedKernel.Models;

internal sealed class SongAddresses
{
    private readonly HashSet<string> _taken;
    private readonly Dictionary<Guid, string> _ofTwins = [];

    public SongAddresses(IReadOnlyList<ChartLineage> charts)
    {
        var byName = charts.Select(chart => (Chart: chart, Mix: chart.On.FirstOrDefault(on => !on.IsGhost)?.Mix))
            .Where(chart => chart.Mix != null).GroupBy(chart => chart.Chart.SongId)
            .Select(song => new Named(song.Key, song.First().Chart.On[0].Song,
                song.Min(chart => chart.Mix!.Value.DisplayOrder()), song.Count()))
            .GroupBy(song => ChartSlugs.SlugifySong(song.Song.Name)).ToArray();
        _taken = byName.Select(name => name.Key).ToHashSet();
        foreach (var name in byName.Where(name => name.Count() > 1))
        foreach (var artist in name.GroupBy(song => ChartSlugs.SlugifySong(song.Song.Artist)))
        foreach (var song in artist.OrderByDescending(song => song.Charts).ThenBy(song => song.Id))
            _ofTwins[song.Id] = Free(artist.Count() == 1
                ? $"{name.Key}-{artist.Key}"
                : $"{name.Key}-{artist.Key}-{MixSlug(song.DebutOrder)}");

        Songs = byName.Select(name => (Address: name.Key, Songs: name.Select(song => song.Id).ToArray()))
            .Concat(_ofTwins.Select(song => (Address: song.Value, Songs: new[] { song.Key })))
            .ToDictionary(each => each.Address, each => (IReadOnlyList<Guid>)each.Songs);
        Charts = charts.Select(chart => _ofTwins.TryGetValue(chart.SongId, out var address)
            ? chart with { On = chart.On.Select(on => on with { Song = on.Song with { Address = address } }).ToArray() }
            : chart).ToArray();
    }

    public IReadOnlyDictionary<string, IReadOnlyList<Guid>> Songs { get; }

    public IReadOnlyList<ChartLineage> Charts { get; }

    private static string MixSlug(int displayOrder)
    {
        return ChartSlugs.MixSlug(Enum.GetValues<MixEnum>().First(mix => mix.DisplayOrder() == displayOrder));
    }

    private string Free(string address)
    {
        var free = address;
        for (var another = 2; !_taken.Add(free); another++) free = $"{address}-{another}";
        return free;
    }

    private sealed record Named(Guid Id, Song Song, int DebutOrder, int Charts);
}

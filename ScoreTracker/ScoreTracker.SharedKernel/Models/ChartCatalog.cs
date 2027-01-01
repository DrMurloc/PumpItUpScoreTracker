using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.SharedKernel.Models;

public sealed class ChartCatalog
{
    private readonly IReadOnlyDictionary<string, IReadOnlyList<Guid>> _addresses;
    private readonly IReadOnlyDictionary<Guid, ChartLineage> _byId;
    private readonly IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>> _byMix;
    private readonly IReadOnlyDictionary<Guid, SongLineage> _songsById;
    private readonly IReadOnlyDictionary<MixEnum, IReadOnlyList<VersionStamp>> _versions;

    public ChartCatalog(IReadOnlyList<ChartLineage> charts, IEnumerable<VersionStamp> versions)
        : this(new SongAddresses(charts), versions)
    {
    }

    private ChartCatalog(SongAddresses addresses, IEnumerable<VersionStamp> versions)
        : this(addresses.Charts.GroupBy(chart => chart.SongId).Select(song => new SongLineage(song.Key, song.ToArray()))
                .ToArray(), addresses.Songs,
            addresses.Charts, addresses.Charts.ToDictionary(chart => chart.Id),
            ByMix(addresses.Charts.SelectMany(chart => chart.On), chart => chart.Mix,
                on => (IReadOnlyDictionary<Guid, Chart>)on.ToDictionary(chart => chart.Id)),
            ByMix(versions, version => version.Mix, on => (IReadOnlyList<VersionStamp>)on.ToArray()))
    {
    }

    private ChartCatalog(IReadOnlyList<SongLineage> songs, IReadOnlyDictionary<string, IReadOnlyList<Guid>> addresses,
        IReadOnlyList<ChartLineage> charts, IReadOnlyDictionary<Guid, ChartLineage> byId,
        IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>> byMix,
        IReadOnlyDictionary<MixEnum, IReadOnlyList<VersionStamp>> versions)
    {
        Songs = songs;
        Charts = charts;
        _songsById = songs.ToDictionary(song => song.Id);
        _addresses = addresses;
        _byId = byId;
        _byMix = byMix;
        _versions = versions;
    }

    public IReadOnlyList<SongLineage> Songs { get; }

    public IReadOnlyList<ChartLineage> Charts { get; }

    public ChartLineage? Find(Guid chartId)
    {
        return _byId.GetValueOrDefault(chartId);
    }

    public IReadOnlyList<SongLineage> SongsAt(string address)
    {
        return _addresses.GetValueOrDefault(address.ToLowerInvariant(), []).Select(song => _songsById[song]).ToArray();
    }

    public IReadOnlyDictionary<Guid, Chart> In(MixEnum mix)
    {
        return OfMix(_byMix, mix);
    }

    public IReadOnlyList<VersionStamp> VersionsOf(MixEnum mix)
    {
        return OfMix(_versions, mix);
    }

    public bool IsFromTheSameReadingAs(ChartCatalog other)
    {
        return ReferenceEquals(_versions, other._versions);
    }

    public ChartCatalog With(Chart learned)
    {
        var before = _byId[learned.Id];
        var after = before with { On = Swap(before.On, before.In(learned.Mix)!, learned) };
        var song = _songsById[before.SongId];
        return new ChartCatalog(
            Swap(Songs, song, song with { Charts = Swap(song.Charts, before, after) }), _addresses,
            Swap(Charts, before, after),
            new Dictionary<Guid, ChartLineage>(_byId) { [learned.Id] = after },
            new Dictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>>(_byMix)
            {
                [learned.Mix] = new Dictionary<Guid, Chart>(In(learned.Mix)) { [learned.Id] = learned }
            },
            _versions);
    }

    private static IReadOnlyDictionary<MixEnum, TAll> ByMix<T, TAll>(IEnumerable<T> all, Func<T, MixEnum> mixOf,
        Func<IEnumerable<T>, TAll> gather)
    {
        var onMixes = all.ToLookup(mixOf);
        return Enum.GetValues<MixEnum>().ToDictionary(mix => mix, mix => gather(onMixes[mix]));
    }

    private static T OfMix<T>(IReadOnlyDictionary<MixEnum, T> byMix, MixEnum mix)
    {
        return byMix.TryGetValue(mix, out var found)
            ? found
            : throw new ArgumentOutOfRangeException(nameof(mix), mix, "The catalog knows no such mix");
    }

    private static IReadOnlyList<T> Swap<T>(IReadOnlyList<T> all, T before, T after) where T : class
    {
        return all.Select(each => ReferenceEquals(each, before) ? after : each).ToArray();
    }
}

using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Patches;

[ExcludeFromCodeCoverage]
internal sealed record SongCatalog(IReadOnlyList<CatalogSong> Songs, IReadOnlyList<(string Song, string Korean)> KoreanNames)
{
    public IEnumerable<string> NamesOn(MixEnum mix) => Songs.Where(song => song.Charts.Any(chart => chart.Mix == mix)).Select(song => song.Name);
}

[ExcludeFromCodeCoverage]
internal sealed record CatalogSong(Guid Id, string Name, string? Artist, IReadOnlyList<CatalogChart> Charts)
{
    public Uri? Jacket { get; init; }

    public IReadOnlyList<CatalogChart> On(MixEnum mix) => Charts.Where(chart => chart.Mix == mix && !chart.IsGhost).ToArray();
}

[ExcludeFromCodeCoverage]
internal sealed record CatalogChart(Guid Id, MixEnum Mix, UpdateChart Chart, bool IsGhost)
{
    public string? AddedIn { get; init; }
}

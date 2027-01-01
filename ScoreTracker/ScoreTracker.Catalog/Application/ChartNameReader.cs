using System.Globalization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.Catalog.Domain.Search;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Catalog.Application;

internal sealed record SearchedCharts(PqlChartSet? Charts, string? Meant);

internal sealed class ChartNameReader(IChartRepository charts, CatalogMemory memory)
{
    private const string Korean = "ko-KR";

    private const CompareOptions ByLettersAlone =
        CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreSymbols;

    public async Task<SearchedCharts> Find(string? text, PqlMixes mixes, Listed of, CancellationToken cancellationToken)
    {
        var typed = PlainSearch.Read(text, mixes.Words);
        var named = typed.Words.Count == 0 ? null : (await GetIndex(of, cancellationToken)).Find(typed.Words);
        var byName = named == null
            ? null
            : PqlChartSet.Of(mixes.Charts.Count, chart => named.Charts.Contains(mixes.Charts[chart].Chart.Id));
        var atLevel = typed.Level == null ? null : new PqlEngine(mixes, PqlPlayer.Nobody).Find(typed.Level);
        return new SearchedCharts(atLevel == null ? byName : byName?.And(atLevel) ?? atLevel,
            named?.Meant is { } meant ? $"{meant} {typed.LevelAsSaid}".TrimEnd() : null);
    }

    public async Task<NameIndex> GetIndex(Listed of, CancellationToken cancellationToken)
    {
        var catalog = await charts.GetCatalog(cancellationToken);
        return await memory.Get(catalog, $"ChartNames__{of}", async () =>
            new NameIndex(catalog, (await charts.GetSongNames(Korean, cancellationToken)).AsReadOnly(), withTheStepArtists: of == Listed.Charts));
    }

    public async Task<IReadOnlyDictionary<string, int>> GetPlaces(CultureInfo reader, CancellationToken cancellationToken)
    {
        var catalog = await charts.GetCatalog(cancellationToken);
        return await memory.Get(catalog, $"ChartNames__Places__{reader.Name}", () =>
        {
            var byLetters = reader.CompareInfo.GetStringComparer(ByLettersAlone);
            return Task.FromResult<IReadOnlyDictionary<string, int>>(catalog.Songs
                .Select(song => song.Song.Name.ToString()).Distinct().GroupBy(name => name, byLetters)
                .OrderBy(alike => alike.Key, byLetters).SelectMany((alike, place) => alike.Select(name => (name, place)))
                .ToDictionary(song => song.name, song => song.place));
        });
    }
}

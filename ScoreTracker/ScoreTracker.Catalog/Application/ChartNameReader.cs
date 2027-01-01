using System.Globalization;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.Catalog.Domain.Search;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed record SearchedCharts(PqlChartSet? Charts, string? Meant);

internal sealed class ChartNameReader(IChartRepository charts, ChartFactReader facts, IMemoryCache cache)
{
    private const string Korean = "ko-KR";

    private const CompareOptions ByLettersAlone =
        CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreSymbols;

    public async Task<SearchedCharts> Find(string? text, PqlMixes mixes, CancellationToken cancellationToken)
    {
        var typed = PlainSearch.Read(text, mixes.Words);
        var named = typed.Words.Count == 0 ? null : (await GetIndex(cancellationToken)).Find(typed.Words);
        var byName = named == null
            ? null
            : PqlChartSet.Of(mixes.Charts.Count, chart => named.Charts.Contains(mixes.Charts[chart].Chart.Id));
        var atLevel = typed.Level == null ? null : new PqlEngine(mixes, PqlPlayer.Nobody).Find(typed.Level);
        return new SearchedCharts(atLevel == null ? byName : byName?.And(atLevel) ?? atLevel,
            named?.Meant is { } meant ? $"{meant} {typed.LevelAsSaid}".TrimEnd() : null);
    }

    public Task<NameIndex> GetIndex(CancellationToken cancellationToken)
    {
        return Kept("ChartNames__Index", async catalog =>
            new NameIndex(catalog, (await charts.GetSongNames(Korean, cancellationToken)).AsReadOnly()), cancellationToken);
    }

    public Task<IReadOnlyDictionary<string, int>> GetPlaces(CultureInfo reader, CancellationToken cancellationToken)
    {
        return Kept($"ChartNames__Places__{reader.Name}", catalog =>
        {
            var byLetters = reader.CompareInfo.GetStringComparer(ByLettersAlone);
            return Task.FromResult<IReadOnlyDictionary<string, int>>(catalog.Songs
                .Select(song => song.Charts[0].On[0].Song.Name.ToString()).Distinct().GroupBy(name => name, byLetters)
                .OrderBy(alike => alike.Key, byLetters).SelectMany((alike, place) => alike.Select(name => (name, place)))
                .ToDictionary(song => song.name, song => song.place));
        }, cancellationToken);
    }

    private async Task<T> Kept<T>(string key, Func<ChartCatalog, Task<T>> make, CancellationToken cancellationToken)
    {
        var catalog = await charts.GetCatalog(cancellationToken);
        if (cache.TryGetValue(key, out (ChartCatalog From, T Made) kept) && catalog.IsFromTheSameReadingAs(kept.From))
            return kept.Made;

        var made = await make(catalog);
        cache.Set(key, (catalog, made), facts.UntilNextRecount());
        return made;
    }
}

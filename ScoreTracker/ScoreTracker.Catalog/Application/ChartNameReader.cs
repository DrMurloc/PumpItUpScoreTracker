using System.Globalization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.Catalog.Domain.Search;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Catalog.Application;

internal sealed record SearchedCharts(PqlChartSet? Charts, string? Meant)
{
    public PqlChartSet? People { get; init; }

    public IReadOnlyList<NameWord> Words { get; init; } = [];
}

internal sealed class ChartNameReader(IChartRepository charts, SongReader songs, CatalogMemory memory)
{
    private const string Korean = "ko-KR";

    private const CompareOptions ByLettersAlone =
        CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreSymbols;

    public async Task<SearchedCharts> Find(string? text, PqlMixes mixes, Listed of, CancellationToken cancellationToken)
    {
        var typed = PlainSearch.Read(text, mixes.Words);
        var atLevel = typed.Level == null ? null : new PqlEngine(mixes, PqlPlayer.Nobody).Find(typed.Level);
        if (typed.Words.Count == 0) return new SearchedCharts(atLevel, null);

        var (byName, meant) = of is Listed.Charts or Listed.Songs
            ? await ByName(typed.Words, mixes, of, cancellationToken)
            : await ByPerson(typed.Words, mixes, of, cancellationToken);
        return byName with
        {
            Charts = atLevel == null ? byName.Charts : byName.Charts!.And(atLevel),
            Meant = meant == null ? null : $"{meant} {typed.LevelAsSaid}".TrimEnd()
        };
    }

    public static StringComparer ByLetters(CultureInfo reader)
    {
        return reader.CompareInfo.GetStringComparer(ByLettersAlone);
    }

    private async Task<(SearchedCharts, string? Meant)> ByName(IReadOnlyList<NameWord> words, PqlMixes mixes, Listed of, CancellationToken cancellationToken)
    {
        var catalog = await charts.GetCatalog(cancellationToken);
        var index = await memory.Get(catalog, $"ChartNames__{of}", async () =>
            NameIndex.OfCharts(catalog, (await charts.GetSongNames(Korean, cancellationToken)).AsReadOnly(), withTheStepArtists: of == Listed.Charts));
        var named = index.Find(words);
        return (new SearchedCharts(PqlChartSet.Of(mixes.Charts.Count, chart => named.Those.Contains(mixes.Charts[chart].Chart.Id)), null), named.Meant);
    }

    private async Task<(SearchedCharts, string? Meant)> ByPerson(IReadOnlyList<NameWord> words, PqlMixes mixes, Listed of, CancellationToken cancellationToken)
    {
        var (catalog, index) = await songs.Read(cancellationToken);
        var named = (await memory.Get(catalog, $"ChartNames__{of}", () => Task.FromResult(NameIndex.OfPeople(index.Of(of).All)))).Find(words);
        var people = mixes.PeopleIn(of);
        var those = PqlChartSet.Of(people.Count, person => named.Those.Contains(people[person].Name));
        return (new SearchedCharts(PqlChartSet.Any(mixes.Charts.Count, those.Each.Select(person => people[person].Charts)), null) { People = those, Words = named.Words }, named.Meant);
    }

    public async Task<IReadOnlyDictionary<string, int>> GetPlaces(CultureInfo reader, CancellationToken cancellationToken)
    {
        var catalog = await charts.GetCatalog(cancellationToken);
        return await memory.Get(catalog, $"ChartNames__Places__{reader.Name}", () =>
        {
            var byLetters = ByLetters(reader);
            return Task.FromResult<IReadOnlyDictionary<string, int>>(catalog.Songs
                .Select(song => song.Song.Name.ToString()).Distinct().GroupBy(name => name, byLetters)
                .OrderBy(alike => alike.Key, byLetters).SelectMany((alike, place) => alike.Select(name => (name, place)))
                .ToDictionary(song => song.name, song => song.place));
        });
    }
}

using System.Collections.Concurrent;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed record PqlHistory(IReadOnlyDictionary<MixEnum, IReadOnlyList<string>> Versions,
    IReadOnlyDictionary<string, int> Years, IReadOnlySet<string> WithCharts, IReadOnlySet<LegacySlot> OldNames)
{
    public static PqlHistory Of(ChartCatalog catalog)
    {
        var all = Enum.GetValues<MixEnum>();
        return new PqlHistory(
            all.ToDictionary(mix => mix, mix => (IReadOnlyList<string>)catalog.VersionsOf(mix)
                .Select(version => version.Version).ToArray()),
            all.Select(mix => (Mix: mix, First: catalog.VersionsOf(mix).Min(version => version.ReleaseDate)))
                .Where(mix => mix.First != null)
                .ToDictionary(mix => PqlFields.MixNames[mix.Mix], mix => mix.First!.Value.Year),
            all.Where(mix => catalog.In(mix).Values.Any(chart => !chart.IsGhost)).Select(mix => PqlFields.MixNames[mix])
                .ToHashSet(),
            catalog.Charts.SelectMany(chart => chart.On).Select(chart => chart.Slot).OfType<LegacySlot>().ToHashSet());
    }
}

internal sealed class PqlSheet
{
    private readonly IReadOnlyDictionary<PqlField, PqlColumn> _columns;
    private readonly IReadOnlyDictionary<PqlLevel, PqlChartSet> _byLevel;
    private readonly IReadOnlyDictionary<PqlLevel, PqlChartSet> _byLevelEver;
    private readonly IReadOnlyDictionary<PqlLevel, PqlChartSet> _byOldNumber;
    private readonly IReadOnlyDictionary<MixEnum, PqlChartSet> _byMix;
    private readonly IReadOnlyDictionary<ChartType, PqlChartSet> _byType;
    private readonly bool[] _isAnotherChart;
    private readonly Lazy<IReadOnlyDictionary<PqlField, IReadOnlyList<PqlPerson>>> _people;
    private readonly int[] _places;
    private readonly IReadOnlyDictionary<Listed, Lazy<PqlEntries>> _entries;
    private readonly ConcurrentDictionary<MixEnum, PqlValues> _versions;

    public PqlSheet(IReadOnlyList<PqlChart> charts, IReadOnlyList<string> skills, PqlHistory history)
    {
        Charts = charts;
        History = history;
        Skills = new PqlValues(skills);
        _versions = new ConcurrentDictionary<MixEnum, PqlValues>();
        _people = new Lazy<IReadOnlyDictionary<PqlField, IReadOnlyList<PqlPerson>>>(() =>
            new Dictionary<PqlField, IReadOnlyList<PqlPerson>>
            {
                [PqlFields.Artist] = PqlPerson.WhoMadeTheSongs(charts), [PqlFields.StepArtist] = PqlPerson.WhoMadeTheSteps(charts)
            });
        _entries = new Dictionary<Listed, Lazy<PqlEntries>>
        {
            [Listed.Songs] = new(() => PqlEntries.Of(charts.Count, charts.Select((facts, chart) => (Song: facts.Chart.Song.Address ?? facts.Chart.Song.Name, chart))
                .GroupBy(each => each.Song, each => each.chart))),
            [Listed.SongArtists] = new(() => PqlEntries.Of(charts.Count, PeopleBehind(PqlFields.Artist).Select(person => person.Charts.Each))),
            [Listed.StepArtists] = new(() => PqlEntries.Of(charts.Count, PeopleBehind(PqlFields.StepArtist).Select(person => person.Charts.Each)))
        };
        _places = charts.Select(facts => facts.Chart.Mix.PlaceInReadingOrder()).ToArray();
        _isAnotherChart = charts.Select((facts, chart) => chart == 0 || charts[chart - 1].Chart.Id != facts.Chart.Id)
            .ToArray();
        _columns = PqlFields.All.Where(field => field is { AboutThePlayer: false, Kind: not PqlKind.Level })
            .ToDictionary(field => field, field => new PqlColumn(field, charts, PqlPlayer.Nobody));
        _byLevel = By(facts => new[] { PqlLife.LevelOf(facts.Chart) }.OfType<PqlLevel>());
        _byLevelEver = By(facts => facts.Life.Select(PqlLife.LevelOf).OfType<PqlLevel>().Distinct());
        _byOldNumber = By<PqlLevel>(facts => facts.Chart.Mix.HasTheOldScale() ? [PqlLife.ByNumber(facts.Chart)] : []);
        _byMix = By<MixEnum>(facts => [facts.Chart.Mix]);
        _byType = By<ChartType>(facts => [facts.Chart.Type]);
        Names = PqlFields.All.Where(field => field.Kind == PqlKind.Text)
            .ToDictionary(field => field, field => new PqlNames(_columns[field].Written));
        Credits = new PqlNames(charts.Select(chart => PqlFields.Artist.CreditOf!(new PqlRow(chart, PqlPlayer.Nobody)))
            .OfType<string>());
    }

    private PqlSheet(PqlSheet before, IReadOnlyList<PqlChart> charts)
    {
        Charts = charts;
        (History, Skills, Names, Credits) = (before.History, before.Skills, before.Names, before.Credits);
        (_byLevel, _byLevelEver, _byOldNumber) = (before._byLevel, before._byLevelEver, before._byOldNumber);
        (_byMix, _byType, _versions) = (before._byMix, before._byType, before._versions);
        (_places, _entries, _isAnotherChart, _people) = (before._places, before._entries, before._isAnotherChart, before._people);
        _columns = new Dictionary<PqlField, PqlColumn>(before._columns)
        {
            [PqlFields.NoteCount] = new(PqlFields.NoteCount, charts, PqlPlayer.Nobody)
        };
    }

    public IReadOnlyList<PqlChart> Charts { get; }

    public PqlHistory History { get; }

    public PqlValues Skills { get; }

    public IReadOnlyDictionary<PqlField, PqlNames> Names { get; }

    public PqlNames Credits { get; }

    public PqlSheet WithTheNoteCountsOf(ChartCatalog catalog)
    {
        return new PqlSheet(this, Charts.Select(facts =>
            catalog.In(facts.Chart.Mix)[facts.Chart.Id] is var now && ReferenceEquals(now, facts.Chart)
                ? facts
                : facts with { Chart = now }).ToArray());
    }

    public PqlChartSet ReadOn(IReadOnlyCollection<MixEnum> mixes)
    {
        var isLookedAt = new bool[Enum.GetValues<MixEnum>().Length];
        foreach (var mix in mixes) isLookedAt[mix.PlaceInReadingOrder()] = true;
        var (read, isRead) = (new List<int>(), false);
        for (var chart = 0; chart < _places.Length; chart++)
        {
            if (_isAnotherChart[chart]) isRead = false;
            if (isRead || !isLookedAt[_places[chart]]) continue;
            isRead = true;
            read.Add(chart);
        }

        return PqlChartSet.Of(Charts.Count, [read.ToArray()]);
    }

    public PqlChartSet EntriesOf(Listed list, PqlChartSet charts)
    {
        return list == Listed.Charts ? charts : charts.EntriesIn(_entries[list].Value);
    }

    public PqlColumn Column(PqlField field)
    {
        return _columns[field];
    }

    public IReadOnlyList<PqlPerson> PeopleBehind(PqlField field)
    {
        return _people.Value[field];
    }

    public PqlChartSet On(MixEnum mix)
    {
        return _byMix.GetValueOrDefault(mix) ?? PqlChartSet.Of(Charts.Count, []);
    }

    public PqlChartSet? Of(ChartType type)
    {
        return _byType.GetValueOrDefault(type);
    }

    public IEnumerable<(PqlLevel Level, PqlChartSet Charts)> Levels(bool ever, bool byOldNumbers)
    {
        return (ever ? _byLevelEver : byOldNumbers ? _byLevel.Concat(_byOldNumber) : _byLevel)
            .Select(level => (level.Key, level.Value));
    }

    public PqlValues VersionsOf(MixEnum mix)
    {
        return _versions.GetOrAdd(mix, static (own, history) => new PqlValues(history.Versions.GetValueOrDefault(own, []),
            areVersions: true, elsewhere: history.Versions.Values.SelectMany(version => version).Distinct()), History);
    }

    private Dictionary<TKey, PqlChartSet> By<TKey>(Func<PqlChart, IEnumerable<TKey>> keysOf) where TKey : notnull
    {
        return Charts.SelectMany((facts, chart) => keysOf(facts).Select(key => (key, chart)))
            .GroupBy(each => each.key, each => each.chart)
            .ToDictionary(those => those.Key, those => PqlChartSet.Of(Charts.Count, [those.ToArray()]));
    }
}

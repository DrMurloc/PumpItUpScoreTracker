using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed class PqlMix
{
    private readonly IReadOnlyDictionary<PqlField, PqlColumn> _columns;
    private readonly IReadOnlyDictionary<(ChartTypeCategory Side, int Number), PqlChartSet> _byFolder;
    private readonly IReadOnlyDictionary<(LegacySlot Name, int Number), PqlChartSet> _byOldLevel;
    private readonly IReadOnlyDictionary<ChartType, PqlChartSet> _byType;
    private readonly IReadOnlyDictionary<PqlField, IReadOnlyList<string>> _listed;

    public PqlMix(MixEnum mix, IReadOnlyList<PqlChart> charts, IReadOnlyList<string> versions,
        IReadOnlyList<string> skills, IReadOnlyDictionary<MixEnum, int> years, IReadOnlySet<LegacySlot> oldNames)
    {
        Mix = mix;
        Years = years.ToDictionary(year => year.Key.GetShortName(), year => year.Value);
        Charts = charts;
        Levels = charts.Select(LevelOf).ToArray();
        var rows = charts.Select(chart => new PqlRow(chart, PqlPlayer.Nobody)).ToArray();
        _columns = PqlFields.All.Where(field => field is { AboutThePlayer: false, Kind: not PqlKind.Level })
            .ToDictionary(field => field, field => new PqlColumn(field, rows));
        _byFolder = Levels.Select((level, chart) => (level, chart)).GroupBy(each => each.level)
            .ToDictionary(folder => folder.Key,
                folder => PqlChartSet.Of(charts.Count, [folder.Select(each => each.chart).ToArray()]));
        _byOldLevel = charts.Select((facts, chart) => (facts.Chart.Slot, Number: (int)facts.Chart.Level, chart))
            .Where(each => each.Slot != null).GroupBy(each => (Name: each.Slot!.Value, each.Number))
            .ToDictionary(level => level.Key,
                level => PqlChartSet.Of(charts.Count, [level.Select(each => each.chart).ToArray()]));
        OldLevels = _byOldLevel.Keys.OrderBy(level => level.Name).ThenBy(level => level.Number).ToArray();
        _byType = charts.Select((facts, chart) => (facts.Chart.Type, chart)).GroupBy(each => each.Type)
            .ToDictionary(type => type.Key,
                type => PqlChartSet.Of(charts.Count, [type.Select(each => each.chart).ToArray()]));
        Folders = _byFolder.Keys.OrderBy(level => level.Side).ThenBy(level => level.Number).ToArray();
        var names = PqlFields.All.Where(field => field.Kind == PqlKind.Text)
            .ToDictionary(field => field, field => new PqlNames(_columns[field].Written));
        var credits = new PqlNames(rows.Select(row => PqlFields.Artist.CreditOf!(row)).OfType<string>());
        var (knownVersions, knownSkills) = (new PqlValues(versions, areVersions: true), new PqlValues(skills));
        var marks = mix.AwardsOf()
            .ToDictionary(plate => PqlFields.PlateNames[plate], plate => plate.GetShorthand(mix));
        PqlWords WordsWith(IReadOnlyDictionary<PqlField, PqlNames> said, bool offersEveryMix) => new(knownVersions,
            knownSkills, said, LastOf(ChartTypeCategory.Single), LastOf(ChartTypeCategory.Double), marks,
            mix.HasTheOldScale(), oldNames, offersEveryMix);
        Words = WordsWith(names, offersEveryMix: true);
        WordsBeforeEveryMix = WordsWith(new Dictionary<PqlField, PqlNames>(names) { [PqlFields.Artist] = credits },
            offersEveryMix: false);
        _listed = PqlFields.All.Where(field => Words.ValuesOf(field) != null)
            .ToDictionary(field => field, ValuesToList);
        Fields = PqlFields.All.Where(Has).ToArray();
    }

    public MixEnum Mix { get; }

    public IReadOnlyList<PqlChart> Charts { get; }

    public IReadOnlyList<(ChartTypeCategory Side, int Number)> Levels { get; }

    public IReadOnlyList<(ChartTypeCategory Side, int Number)> Folders { get; }

    public IReadOnlyList<(LegacySlot Name, int Number)> OldLevels { get; }

    public IReadOnlyList<PqlField> Fields { get; }

    public IReadOnlyDictionary<string, int> Years { get; }

    public PqlWords Words { get; }

    public PqlWords WordsBeforeEveryMix { get; }

    public PqlColumn Column(PqlField field)
    {
        return _columns[field];
    }

    public PqlChartSet In((ChartTypeCategory Side, int Number) folder)
    {
        return _byFolder[folder];
    }

    public PqlChartSet In((LegacySlot Name, int Number) level)
    {
        return _byOldLevel[level];
    }

    public PqlChartSet? Of(ChartType type)
    {
        return _byType.GetValueOrDefault(type);
    }

    public IReadOnlyList<string> Listed(PqlField field)
    {
        return _listed.GetValueOrDefault(field, []);
    }

    public static string CacheKey(MixEnum mix)
    {
        return CacheKeys.Mix("Pql", mix, "Facts");
    }

    private bool Has(PqlField field)
    {
        if (field.Kind == PqlKind.Level) return Charts.Count > 0;
        if (!field.AboutThePlayer) return _columns[field].Known.Count > 0;
        if (field == PqlFields.Score) return !Mix.UsesLegacyScoring();
        if (field == PqlFields.Plate) return Mix.AwardsOf().Count > 0;
        return field != PqlFields.CountsIn || Mix.HasPumbility();
    }

    private IReadOnlyList<string> ValuesToList(PqlField field)
    {
        var all = Words.ValuesOf(field)!.All;
        if (field == PqlFields.Grade)
        {
            var given = Mix.UsesLegacyScoring()
                ? Enum.GetNames<XXLetterGrade>()
                : PhoenixLetterGradeHelperMethods.LadderFor(Mix).Select(grade => PqlFields.GradeNames[grade]);
            return all.Intersect(given).ToArray();
        }

        if (field == PqlFields.Plate)
            return all.Intersect(Mix.AwardsOf().Select(plate => PqlFields.PlateNames[plate])).ToArray();
        if (field.AboutThePlayer || (field.Kind == PqlKind.Scale && field != PqlFields.DebutMix)) return all;
        var here = all.Where(value => _columns[field].ChartsCalled(PqlText.Same(value)).Length > 0);
        return (field.Kind == PqlKind.List ? here.Order(StringComparer.Ordinal) : here).ToArray();
    }

    private int LastOf(ChartTypeCategory side)
    {
        return Folders.Where(folder => folder.Side == side).Select(folder => folder.Number)
            .DefaultIfEmpty(PqlLevel.Highest).Max();
    }

    private static (ChartTypeCategory Side, int Number) LevelOf(PqlChart facts)
    {
        var chart = facts.Chart;
        var side = chart.Type.Category();
        return (side, side == ChartTypeCategory.CoOp ? chart.PlayerCount : (int)chart.Level);
    }
}

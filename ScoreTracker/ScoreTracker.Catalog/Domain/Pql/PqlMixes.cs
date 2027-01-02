using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed class PqlMixes
{
    private readonly Lazy<IReadOnlyDictionary<MixEnum, PqlMixes>> _alone;
    private readonly bool _areReadAlone;
    private readonly Lazy<PqlMixes> _eachAlone;
    private readonly Lazy<IReadOnlyList<PqlField>> _fields;
    private readonly Lazy<IReadOnlyList<(ChartTypeCategory Side, int Number)>> _folders;
    private readonly Lazy<IReadOnlyDictionary<PqlField, IReadOnlyList<string>>> _listed;
    private readonly PqlSheet _sheet;
    private readonly Lazy<PqlWords> _words;
    private readonly Lazy<PqlWords> _wordsBeforeEveryMix;

    public PqlMixes(PqlSheet sheet, IEnumerable<MixEnum> mixes) : this(sheet, mixes, areReadAlone: false)
    {
    }

    private PqlMixes(PqlSheet sheet, IEnumerable<MixEnum> mixes, bool areReadAlone)
    {
        _sheet = sheet;
        _areReadAlone = areReadAlone;
        Each = mixes.Distinct().InReadingOrder().ToArray();
        All = areReadAlone ? PqlChartSet.Any(sheet.Charts.Count, Each.Select(sheet.On)) : sheet.ReadOn(Each);
        _alone = new Lazy<IReadOnlyDictionary<MixEnum, PqlMixes>>(() => Each.ToDictionary(mix => mix, mix => LookingAt([mix])));
        _eachAlone = new Lazy<PqlMixes>(() => new PqlMixes(sheet, Each, areReadAlone: true));
        _folders = new Lazy<IReadOnlyList<(ChartTypeCategory Side, int Number)>>(() => FoldersOf(PqlFields.Level));
        _words = new Lazy<PqlWords>(() => WordsWith(sheet.Names, offersEveryMix: true));
        _wordsBeforeEveryMix = new Lazy<PqlWords>(() => WordsWith(
            new Dictionary<PqlField, PqlNames>(sheet.Names) { [PqlFields.Artist] = sheet.Credits },
            offersEveryMix: false));
        _listed = new Lazy<IReadOnlyDictionary<PqlField, IReadOnlyList<string>>>(() => PqlFields.All
            .Where(field => Words.ValuesOf(field) != null).ToDictionary(field => field, ValuesToList));
        _fields = new Lazy<IReadOnlyList<PqlField>>(() => PqlFields.All.Where(Has).ToArray());
    }

    public IReadOnlyList<MixEnum> Each { get; }

    public MixEnum Newest => Each[0];

    public bool AreSeveral => Each.Count > 1;

    public bool AreAll => Each.Count == Enum.GetValues<MixEnum>().Length;

    public PqlMixes EachAlone => _eachAlone.Value;

    public IReadOnlyList<PqlChart> Charts => _sheet.Charts;

    public PqlChartSet All { get; }

    public IReadOnlyList<(ChartTypeCategory Side, int Number)> Folders => _folders.Value;

    public IReadOnlyList<PqlField> Fields => _fields.Value;

    public IReadOnlyDictionary<string, int> Years => _sheet.History.Years;

    public PqlWords Words => _words.Value;

    public PqlWords WordsBeforeEveryMix => _wordsBeforeEveryMix.Value;

    private bool ReadsOldNumbers => _areReadAlone || (!AreSeveral && Newest.HasTheOldScale());

    public static string CacheKey(MixEnum mix)
    {
        return CacheKeys.Mix("Pql", mix, "Facts");
    }

    public PqlMixes LookingAt(IEnumerable<MixEnum> mixes)
    {
        return new PqlMixes(_sheet, mixes);
    }

    public PqlMixes Alone(MixEnum mix)
    {
        return _alone.Value[mix];
    }

    public bool HasCharts(MixEnum mix)
    {
        return On(mix).Count > 0;
    }

    public PqlMixes WithTheNoteCountsOf(ChartCatalog catalog)
    {
        return new PqlMixes(_sheet.WithTheNoteCountsOf(catalog), Each);
    }

    public int Count(Contracts.Listed of, PqlChartSet charts, PqlChartSet? among = null)
    {
        var entries = EntriesOf(of, charts);
        return among == null ? entries.Count : entries.CountWith(among);
    }

    public PqlChartSet EntriesOf(Contracts.Listed of, PqlChartSet charts)
    {
        return _sheet.EntriesOf(of, charts);
    }

    public IReadOnlyList<PqlPerson> PeopleIn(Contracts.Listed of)
    {
        return PeopleBehind(of == Contracts.Listed.StepArtists ? PqlFields.StepArtist : PqlFields.Artist);
    }

    public PqlColumn Column(PqlField field)
    {
        return _sheet.Column(field);
    }

    public IReadOnlyList<PqlPerson> PeopleBehind(PqlField field)
    {
        return _sheet.PeopleBehind(field);
    }

    public PqlChartSet On(MixEnum mix)
    {
        return _sheet.On(mix);
    }

    public PqlValues VersionsOf(MixEnum mix)
    {
        return _sheet.VersionsOf(mix);
    }

    public bool SomebodyHasTheChartsOf(string mix)
    {
        return _sheet.History.WithCharts.Contains(mix);
    }

    public IEnumerable<(PqlLevel Level, PqlChartSet Charts)> ByLevel(PqlField field)
    {
        return _sheet.Levels(ever: field == PqlFields.EverLevel, ReadsOldNumbers);
    }

    public IReadOnlyList<PqlLevel> LevelsOf(PqlField field)
    {
        return ByLevel(field).Where(level => level.Charts.CountWith(All) > 0).Select(level => level.Level)
            .OrderBy(level => level.Side).ThenBy(level => level.Number).ToArray();
    }

    public IReadOnlyList<(ChartTypeCategory Side, int Number)> FoldersOf(PqlField field)
    {
        return LevelsOf(field).Where(level => level.Side.OldName() == null)
            .Select(level => (level.Side.OfTheMap()!.Value, level.Number!.Value)).ToArray();
    }

    public PqlChartSet In((ChartTypeCategory Side, int Number) folder)
    {
        var level = new PqlLevel(PqlSides.Of(folder.Side), folder.Number);
        return ByLevel(PqlFields.Level).Where(each => each.Level == level).Select(each => each.Charts).First();
    }

    public PqlChartSet? Of(ChartType type)
    {
        return _sheet.Of(type) is { } those && those.CountWith(All) > 0 ? those : null;
    }

    public IReadOnlyList<string> Listed(PqlField field)
    {
        return _listed.Value.GetValueOrDefault(field, []);
    }

    private PqlWords WordsWith(IReadOnlyDictionary<PqlField, PqlNames> names, bool offersEveryMix)
    {
        var marks = new Dictionary<string, string>();
        foreach (var mix in Each)
        foreach (var plate in mix.AwardsOf())
            marks.TryAdd(PqlFields.PlateNames[plate], plate.GetShorthand(mix));
        var versions = _sheet.VersionsOf(Newest);
        if (AreSeveral) versions = versions.LookedAtWith(Each.Skip(1).Select(_sheet.VersionsOf));
        return new PqlWords(versions, _sheet.Skills, names, LastOf(ChartTypeCategory.Single),
            LastOf(ChartTypeCategory.Double), marks, PqlFields.MixNames[Newest], Each.Any(mix => mix.HasTheOldScale()),
            _sheet.History.OldNames, offersEveryMix);
    }

    private bool Has(PqlField field)
    {
        if (field.Kind == PqlKind.Level) return All.Count > 0;
        if (!field.AboutThePlayer) return Column(field).Known.CountWith(All) > 0;
        if (field == PqlFields.Score) return Each.Any(mix => !mix.UsesLegacyScoring());
        if (field == PqlFields.Plate) return Each.Any(mix => mix.AwardsOf().Count > 0);
        return field != PqlFields.CountsIn || Each.Any(mix => mix.HasPumbility());
    }

    private IReadOnlyList<string> ValuesToList(PqlField field)
    {
        var all = Words.ValuesOf(field)!.All;
        if (field == PqlFields.Grade) return all.Intersect(Each.SelectMany(GradesOf)).ToArray();
        if (field == PqlFields.Plate)
            return all.Intersect(Each.SelectMany(mix => mix.AwardsOf()).Select(plate => PqlFields.PlateNames[plate]))
                .ToArray();
        if (field.HoldsMixes) field = field == PqlFields.DebutMix ? field : PqlFields.OnMix;
        else if (field.AboutThePlayer || field.Kind == PqlKind.Scale) return all;
        var column = Column(field);
        var here = all.Where(value => column.ChartsCalled(PqlText.Same(value)).Any(All.Holds));
        return (field.Kind == PqlKind.List ? here.Order(StringComparer.Ordinal) : here).ToArray();
    }

    private static IEnumerable<string> GradesOf(MixEnum mix)
    {
        return mix.UsesLegacyScoring()
            ? Enum.GetNames<XXLetterGrade>()
            : PhoenixLetterGradeHelperMethods.LadderFor(mix).Select(grade => PqlFields.GradeNames[grade]);
    }

    private int LastOf(ChartTypeCategory side)
    {
        return Folders.Where(folder => folder.Side == side).Select(folder => folder.Number)
            .DefaultIfEmpty(PqlLevel.Highest).Max();
    }
}

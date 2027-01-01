using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Pql;

internal readonly record struct PqlName(string Written, string Folded);

internal sealed class PqlNames
{
    private readonly IReadOnlyDictionary<char, PqlName[]> _byFirstLetter;
    private readonly Lazy<IReadOnlyList<(string Written, string Folded, int Length)>> _withAQuoteInside;
    private readonly IReadOnlyDictionary<string, string> _written;

    public PqlNames(IEnumerable<string> names)
    {
        All = names.Select(name => new PqlName(name, PqlText.Same(name)))
            .Where(name => name.Folded.Length > 0)
            .DistinctBy(name => name.Folded, StringComparer.Ordinal)
            .ToArray();
        _written = All.ToDictionary(name => name.Folded, name => name.Written, StringComparer.Ordinal);
        _byFirstLetter = All.GroupBy(name => name.Folded[0])
            .ToDictionary(names => names.Key, names => names.OrderByDescending(name => name.Folded.Length).ToArray());
        _withAQuoteInside = new Lazy<IReadOnlyList<(string Written, string Folded, int Length)>>(() => All
            .Where(name => name.Folded.Contains('\'') || name.Folded.Contains('"'))
            .SelectMany(name => new[]
            {
                (name.Written, Typed: name.Written),
                (name.Written, Typed: name.Written.Replace("'", "''").Replace("’", "’’"))
            })
            .Select(name => (name.Written, Folded: PqlText.Fold(name.Typed), name.Typed.Length))
            .ToArray());
    }

    public IReadOnlyList<PqlName> All { get; }

    public IReadOnlyList<(string Written, string Folded, int Length)> WithAQuoteInside => _withAQuoteInside.Value;

    public IReadOnlyList<PqlName> StartingWith(char letter)
    {
        var folded = PqlText.Fold(letter.ToString());
        return folded.Length > 0 ? _byFirstLetter.GetValueOrDefault(folded[0], []) : [];
    }

    public bool Knows(string said)
    {
        return _written.ContainsKey(PqlText.Same(said));
    }

    public string? Written(string said)
    {
        return _written.GetValueOrDefault(PqlText.Same(said));
    }

    public bool GoesOnFrom(string typed)
    {
        var start = PqlText.Fold(typed).TrimEnd();
        return start.Length > 0 && StartingWith(start[0]).Any(name =>
            name.Folded.Length > start.Length && name.Folded.StartsWith(start, StringComparison.Ordinal));
    }
}

internal sealed class PqlWords
{
    private readonly IReadOnlyDictionary<string, string> _marks;
    private readonly IReadOnlyDictionary<PqlField, PqlNames> _names;
    private readonly IReadOnlySet<LegacySlot> _oldNames;
    private readonly PqlValues _skills;
    private readonly PqlValues _versions;

    public PqlWords(PqlValues versions, PqlValues skills, IReadOnlyDictionary<PqlField, PqlNames> names, int lastSingle,
        int lastDouble, IReadOnlyDictionary<string, string> marks, string newestMix, bool hasTheOldScale,
        IReadOnlySet<LegacySlot> oldNames, bool offersEveryMix)
    {
        _marks = marks;
        _names = names;
        _oldNames = oldNames;
        _versions = versions;
        _skills = skills;
        LastSingle = lastSingle;
        LastDouble = lastDouble;
        NewestMix = newestMix;
        HasTheOldScale = hasTheOldScale;
        OffersEveryMix = offersEveryMix;
        WithAQuoteInside = names.Values.SelectMany(each => each.WithAQuoteInside).OrderByDescending(name => name.Length)
            .ToArray();
    }

    public static PqlWords OfNoMix { get; } = new(new PqlValues([], areVersions: true), new PqlValues([]),
        PqlFields.All.Where(field => field.Kind == PqlKind.Text).ToDictionary(field => field, _ => new PqlNames([])),
        PqlLevel.Highest, PqlLevel.Highest, new Dictionary<string, string>(), newestMix: "", hasTheOldScale: true,
        Enum.GetValues<LegacySlot>().ToHashSet(), offersEveryMix: false);

    public PqlNames Songs => _names[PqlFields.Song];

    public string NewestMix { get; }

    public bool HasTheOldScale { get; }

    public bool OffersEveryMix { get; }

    public int LastSingle { get; }

    public int LastDouble { get; }

    public IReadOnlyList<(string Written, string Folded, int Length)> WithAQuoteInside { get; }

    public bool SomeMixHas(PqlSide side)
    {
        return side.OldName() is not { } name || _oldNames.Contains(name);
    }

    public bool Offers(PqlField field)
    {
        return OffersEveryMix || !field.WaitsForEveryMix;
    }

    public PqlValues? ValuesOf(PqlField field)
    {
        if (field == PqlFields.Version) return _versions;
        return field == PqlFields.Skill ? _skills : field.Values;
    }

    public PqlAtom Called(PqlField field, string value)
    {
        return PqlAtom.Of(value) with
        {
            Spelled = field == PqlFields.Plate ? _marks.GetValueOrDefault(value) : null
        };
    }

    public PqlNames? NamesOf(PqlField field)
    {
        return _names.GetValueOrDefault(field);
    }

    public bool Knows(string said)
    {
        return _names.Values.Any(names => names.Knows(said)) ||
               PqlFields.All.Where(Offers).Any(field => ValuesOf(field)?.IsExact(said) == true);
    }

    public int LastLevelOf(PqlSide side)
    {
        return side switch
        {
            PqlSide.Single => LastSingle,
            PqlSide.Double => LastDouble,
            PqlSide.CoOp => PqlLevel.MostPlayers,
            _ => PqlLevel.Highest
        };
    }
}

namespace ScoreTracker.Catalog.Domain.Pql;

internal readonly record struct PqlName(string Written, string Folded);

internal sealed class PqlNames
{
    private readonly IReadOnlyDictionary<char, PqlName[]> _byFirstLetter;
    private readonly IReadOnlySet<string> _folded;

    public PqlNames(IEnumerable<string> names)
    {
        All = names.Select(name => new PqlName(name, PqlText.Same(name)))
            .Where(name => name.Folded.Length > 0)
            .DistinctBy(name => name.Folded, StringComparer.Ordinal)
            .ToArray();
        _folded = All.Select(name => name.Folded).ToHashSet(StringComparer.Ordinal);
        _byFirstLetter = All.GroupBy(name => name.Folded[0])
            .ToDictionary(names => names.Key, names => names.OrderByDescending(name => name.Folded.Length).ToArray());
    }

    public IReadOnlyList<PqlName> All { get; }

    public IReadOnlyList<PqlName> StartingWith(char letter)
    {
        var folded = PqlText.Fold(letter.ToString());
        return folded.Length > 0 ? _byFirstLetter.GetValueOrDefault(folded[0], []) : [];
    }

    public bool Knows(string said)
    {
        return _folded.Contains(PqlText.Same(said));
    }
}

internal sealed class PqlWords
{
    private readonly PqlValues _skills;
    private readonly PqlValues _versions;

    public PqlWords(IReadOnlyList<string> versions, IReadOnlyList<string> skills, IEnumerable<string> songs,
        IEnumerable<string> artists, int lastSingle, int lastDouble)
    {
        _versions = new PqlValues(versions, areVersions: true);
        _skills = new PqlValues(skills);
        Songs = new PqlNames(songs);
        Artists = new PqlNames(artists);
        LastSingle = lastSingle;
        LastDouble = lastDouble;
        WithAQuoteInside = Songs.All.Concat(Artists.All)
            .Where(name => name.Folded.Contains('\'') || name.Folded.Contains('"'))
            .SelectMany(name => new[]
            {
                (name.Written, Typed: name.Written),
                (name.Written, Typed: name.Written.Replace("'", "''").Replace("’", "’’"))
            })
            .Select(name => (name.Written, Folded: PqlText.Fold(name.Typed), name.Typed.Length))
            .OrderByDescending(name => name.Length)
            .ToArray();
    }

    public PqlNames Songs { get; }

    public PqlNames Artists { get; }

    public int LastSingle { get; }

    public int LastDouble { get; }

    public IReadOnlyList<(string Written, string Folded, int Length)> WithAQuoteInside { get; }

    public PqlValues? ValuesOf(PqlField field)
    {
        if (field == PqlFields.Version) return _versions;
        return field == PqlFields.Skill ? _skills : field.Values;
    }

    public PqlNames? NamesOf(PqlField field)
    {
        if (field == PqlFields.Song) return Songs;
        return field == PqlFields.Artist ? Artists : null;
    }

    public bool Knows(string said)
    {
        return Songs.Knows(said) || Artists.Knows(said) ||
               PqlFields.All.Any(field => ValuesOf(field)?.IsExact(said) == true);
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

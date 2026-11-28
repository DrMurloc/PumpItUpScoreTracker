namespace ScoreTracker.Web.Services;

public sealed record ShareCardOptions
{
    public const string SettingKey = "ShareCard__Options";

    private const string Version = "v1";

    public bool SongNames { get; init; }
    public bool LetterGrades { get; init; } = true;
    public bool Plates { get; init; } = true;
    public bool Scores { get; init; }
    public bool IncludeBrokenScores { get; init; } = true;
    public bool Pumbility { get; init; }
    public bool ExpectedGains { get; init; }
    public bool Skills { get; init; }
    public bool BoundaryTodo { get; init; } = true;
    public bool BoundaryPass { get; init; } = true;
    public bool ColorByLetterGrade { get; init; }
    public bool ColorByPlate { get; init; }
    public bool BoundaryOtherMixes { get; init; }
    public bool BoundaryBroken { get; init; } = true;
    public bool BoundaryTop50 { get; init; }

    public static ShareCardOptions Default => new();

    private static ShareCardOptions AllOff => new()
    {
        LetterGrades = false, Plates = false, IncludeBrokenScores = false,
        BoundaryTodo = false, BoundaryPass = false, BoundaryBroken = false
    };

    public string Serialize()
    {
        var flags = new List<string> { Version };
        foreach (var (name, value) in Flags())
            if (value)
                flags.Add(name);
        return string.Join(',', flags);
    }

    public static ShareCardOptions Parse(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored)) return Default;
        var tokens = stored.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!tokens.Contains(Version)) return Default;
        return AllOff with
        {
            SongNames = tokens.Contains(nameof(SongNames)),
            LetterGrades = tokens.Contains(nameof(LetterGrades)),
            Plates = tokens.Contains(nameof(Plates)),
            Scores = tokens.Contains(nameof(Scores)),
            IncludeBrokenScores = tokens.Contains(nameof(IncludeBrokenScores)),
            Pumbility = tokens.Contains(nameof(Pumbility)),
            ExpectedGains = tokens.Contains(nameof(ExpectedGains)),
            Skills = tokens.Contains(nameof(Skills)),
            BoundaryTodo = tokens.Contains(nameof(BoundaryTodo)),
            BoundaryPass = tokens.Contains(nameof(BoundaryPass)),
            ColorByLetterGrade = tokens.Contains(nameof(ColorByLetterGrade)),
            ColorByPlate = tokens.Contains(nameof(ColorByPlate)),
            BoundaryOtherMixes = tokens.Contains(nameof(BoundaryOtherMixes)),
            BoundaryBroken = tokens.Contains(nameof(BoundaryBroken)),
            BoundaryTop50 = tokens.Contains(nameof(BoundaryTop50))
        };
    }

    private IEnumerable<(string Name, bool Value)> Flags()
    {
        yield return (nameof(SongNames), SongNames);
        yield return (nameof(LetterGrades), LetterGrades);
        yield return (nameof(Plates), Plates);
        yield return (nameof(Scores), Scores);
        yield return (nameof(IncludeBrokenScores), IncludeBrokenScores);
        yield return (nameof(Pumbility), Pumbility);
        yield return (nameof(ExpectedGains), ExpectedGains);
        yield return (nameof(Skills), Skills);
        yield return (nameof(BoundaryTodo), BoundaryTodo);
        yield return (nameof(BoundaryPass), BoundaryPass);
        yield return (nameof(ColorByLetterGrade), ColorByLetterGrade);
        yield return (nameof(ColorByPlate), ColorByPlate);
        yield return (nameof(BoundaryOtherMixes), BoundaryOtherMixes);
        yield return (nameof(BoundaryBroken), BoundaryBroken);
        yield return (nameof(BoundaryTop50), BoundaryTop50);
    }
}

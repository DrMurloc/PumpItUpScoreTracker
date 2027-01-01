namespace ScoreTracker.Catalog.Contracts;

public enum FilterPart
{
    Level,
    Type,
    YourScores,
    Skills,
    SongArtist,
    StepArtist,
    SongType,
    Channel,
    OtherMixes,
    GradePlateAndLists,
    HowHard,
    SpeedAndLength,
    ThroughTheMixes
}

public enum FilterKind
{
    OldLevel,
    EverLevel,
    Type,
    YourScores,
    Skill,
    SongArtist,
    StepArtist,
    SongType,
    Channel,
    PassedOn,
    Grade,
    Score,
    Plate,
    SavedIn,
    CountsIn,
    RecordedDays,
    PassDifficulty,
    ScoreDifficulty,
    ScoringLevel,
    Nps,
    NoteCount,
    Bpm,
    BpmChanges,
    Duration,
    Debut,
    Change,
    Version,
    UpToVersion,
    DebutMix,
    OnMix
}

[ExcludeFromCodeCoverage]
public sealed record FilterPress(FilterKind Kind, string? Choice);

[ExcludeFromCodeCoverage]
public sealed record FilterAsOptions(string Filter, int Count, IReadOnlyList<FilterFolder> Folders,
    IReadOnlyList<FilterChoices> Choices, IReadOnlyList<PqlHelpCondition> Conditions)
{
    public bool IsWhole { get; init; } = true;
}

[ExcludeFromCodeCoverage]
public sealed record FilterFolder(FilterLevel Level, int All, int Left, bool IsLit);

[ExcludeFromCodeCoverage]
public sealed record FilterChoices(FilterPart Part, FilterKind Kind, IReadOnlyList<FilterChoice> All);

[ExcludeFromCodeCoverage]
public sealed record FilterChoice(string Pql, PqlMeaning Means, bool IsOn, int Count);

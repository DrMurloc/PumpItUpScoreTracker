namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record SongLineRecord(IReadOnlyList<SongLineBar> Bars, HardestPart? Hardest, decimal End,
    bool HasMarkers);

[ExcludeFromCodeCoverage]
public sealed record SongLineBar(double Height, SectionDifficulty Difficulty);

[ExcludeFromCodeCoverage]
public sealed record HardestPart(decimal Start, decimal End, string? Skill);

public enum SectionDifficulty
{
    None,
    NearlyHard,
    Hard,
    Hardest
}

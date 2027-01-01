namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PatchSongAnswer(bool IsIn)
{
    public IReadOnlyList<string> Wrong { get; init; } = [];

    public string? Why { get; init; }
}

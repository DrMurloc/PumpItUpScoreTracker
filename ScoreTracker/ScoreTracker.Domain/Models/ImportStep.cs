namespace ScoreTracker.Domain.Models;

[ExcludeFromCodeCoverage]
public sealed record ImportStep(int? Page = null, int Saved = 0, int Total = 0)
{
    public bool IsOfEveryPage { get; private init; }

    public int Level { get; private init; }

    public int Levels { get; private init; }

    public static ImportStep Reading(int page) => new(page);

    public static ImportStep ReadingEveryPage(int page) => new(page) { IsOfEveryPage = true };

    public static ImportStep Counting(int level, int levels) => new() { Level = level, Levels = levels };

    public static ImportStep Saving(int saved, int total) => new(null, saved, total);
}

namespace ScoreTracker.Domain.Models;

[ExcludeFromCodeCoverage]
public sealed record ImportStep(int? Page = null, int Saved = 0, int Total = 0)
{
    public static ImportStep Reading(int page) => new(page);

    public static ImportStep Saving(int saved, int total) => new(null, saved, total);
}

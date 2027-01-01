namespace ScoreTracker.Catalog.Domain.StepReleases;

internal sealed class UnfitSnapshotException(string why, string? which = null) : Exception(why)
{
    public string InFull => which == null ? Message : $"{Message} {which}";

    public string AsACrash(string what) => $"{what} {Message} Nothing changed, and it isn’t tried again.{(which == null ? "" : $"\n{which}")}";
}

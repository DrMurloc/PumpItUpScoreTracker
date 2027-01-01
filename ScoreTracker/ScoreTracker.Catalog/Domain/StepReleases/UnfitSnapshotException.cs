namespace ScoreTracker.Catalog.Domain.StepReleases;

internal sealed class UnfitSnapshotException(string why) : Exception(why);

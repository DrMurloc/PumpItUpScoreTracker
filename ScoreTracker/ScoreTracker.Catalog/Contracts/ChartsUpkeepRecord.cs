namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ChartsUpkeepRecord(int NamesWithoutAChart, PatchFoundRecord? Out, IReadOnlyList<(string Version, int Songs)> Waiting);

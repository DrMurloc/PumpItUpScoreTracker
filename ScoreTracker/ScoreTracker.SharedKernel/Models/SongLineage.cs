namespace ScoreTracker.SharedKernel.Models;

public sealed record SongLineage(Guid Id, IReadOnlyList<ChartLineage> Charts);

namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record GrudgeSlide(Guid ChartId, IReadOnlyList<bool> Passes);

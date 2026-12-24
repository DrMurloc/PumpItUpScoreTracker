namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record Achieved(Guid? ChartId, int? Number, int? Of, int? Score);

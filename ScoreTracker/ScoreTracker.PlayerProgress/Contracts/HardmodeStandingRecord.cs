namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record HardmodeStandingRecord(double Total, int Held, int? Place, int Field, int QualifyingCharts);

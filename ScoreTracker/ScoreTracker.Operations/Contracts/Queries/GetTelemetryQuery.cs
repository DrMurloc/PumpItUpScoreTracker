namespace ScoreTracker.Operations.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetTelemetryQuery(bool Again = false) : IQuery<TelemetryRecord?>;

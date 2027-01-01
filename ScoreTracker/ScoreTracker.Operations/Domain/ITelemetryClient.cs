using ScoreTracker.Operations.Contracts;

namespace ScoreTracker.Operations.Domain;

internal interface ITelemetryClient
{
    Task<TelemetryRecord> Read(CancellationToken cancellationToken);
}

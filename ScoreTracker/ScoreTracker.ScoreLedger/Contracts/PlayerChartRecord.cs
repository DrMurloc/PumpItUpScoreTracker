using ScoreTracker.Domain.Models;

namespace ScoreTracker.ScoreLedger.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PlayerChartRecord(Guid UserId, RecordedPhoenixScore Record);

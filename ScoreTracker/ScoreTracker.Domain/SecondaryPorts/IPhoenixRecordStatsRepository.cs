using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IPhoenixRecordStatsRepository
{
    Task UpdateScoreStats(MixEnum mix, Guid userId, IEnumerable<PhoenixRecordStats> stats,
        CancellationToken cancellationToken = default);
}

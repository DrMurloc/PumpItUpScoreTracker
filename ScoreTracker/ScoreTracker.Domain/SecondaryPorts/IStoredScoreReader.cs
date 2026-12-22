using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IStoredScoreReader
{
    Task<StoredScores> GetStoredScores(MixEnum mix, Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> GetPlayers(MixEnum mix, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChartFirsts>> GetChartFirsts(MixEnum mix, CancellationToken cancellationToken = default);
}

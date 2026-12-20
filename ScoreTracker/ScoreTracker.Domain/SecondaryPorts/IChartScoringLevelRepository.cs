using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IChartScoringLevelRepository
{
    Task SaveScoringLevel(MixEnum mix, Guid chartId, double? scoringLevel, CancellationToken cancellationToken);

    Task<IDictionary<Guid, double>> GetScoringLevels(MixEnum mix, CancellationToken cancellationToken);
}

using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IDailyStepReader
{
    Task<IEnumerable<Guid>> GetCurrentChartIds(MixEnum mix, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LimboDay>> GetLimboDays(MixEnum mix, CancellationToken cancellationToken = default);
}

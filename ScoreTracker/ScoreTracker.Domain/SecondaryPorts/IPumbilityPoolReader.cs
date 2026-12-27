using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IPumbilityPoolReader
{
    Task<IReadOnlySet<Guid>> GetChartsInPool(MixEnum mix, Guid userId, CancellationToken cancellationToken);
}

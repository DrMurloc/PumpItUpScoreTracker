using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IFeatureToggleRepository
{
    Task<IReadOnlyList<FeatureToggleRecord>> GetAll(CancellationToken cancellationToken);

    Task SetState(FeatureToggle toggle, FeatureState state, DateTimeOffset changedAt,
        CancellationToken cancellationToken);
}

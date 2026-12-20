using ScoreTracker.Domain.Models;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IFeatureToggleReader
{
    bool IsOnFor(FeatureToggle toggle, User? person);
}

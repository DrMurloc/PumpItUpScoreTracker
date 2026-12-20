using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Web.Services;

public sealed class FeatureGate(IFeatureToggleReader toggles, ICurrentUserAccessor currentUser)
{
    public bool IsOn(FeatureToggle toggle)
    {
        return toggles.IsOnFor(toggle, currentUser.IsLoggedIn ? currentUser.User : null);
    }
}

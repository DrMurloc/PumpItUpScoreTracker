using Moq;
using ScoreTracker.Communities.Application;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Tests.TestHelpers;

internal static class ACommunityMap
{
    public static IFeatureToggleReader Being(FeatureState state)
    {
        var toggles = new Mock<IFeatureToggleReader>();
        toggles.Setup(t => t.IsOnFor(FeatureToggle.CommunityMap, It.IsAny<User?>()))
            .Returns((FeatureToggle _, User? person) => state.IsOnFor(person));
        return toggles.Object;
    }

    public static CommunityFinder FinderOver(Mock<ICommunityRepository> communities,
        Mock<ICurrentUserAccessor> currentUser, FeatureState state = FeatureState.SemiDark)
    {
        return new CommunityFinder(communities.Object, currentUser.Object, Being(state));
    }
}

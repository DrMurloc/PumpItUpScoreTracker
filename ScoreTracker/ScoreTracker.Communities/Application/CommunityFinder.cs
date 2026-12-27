using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Application;

internal sealed class CommunityFinder(
    ICommunityRepository communities,
    ICurrentUserAccessor currentUser,
    IFeatureToggleReader toggles)
{
    public bool IsLive => toggles.IsOnFor(FeatureToggle.CommunityMap, null);

    public bool ShowsPlaces =>
        toggles.IsOnFor(FeatureToggle.CommunityMap, currentUser.IsLoggedIn ? currentUser.User : null);

    public Task<Community?> Find(Name name, CancellationToken cancellationToken)
    {
        return Find(name, ShowsPlaces, cancellationToken);
    }

    public Task<Community?> FindAsEverybody(Name name, CancellationToken cancellationToken)
    {
        return Find(name, IsLive, cancellationToken);
    }

    public async Task<Name?> NameOf(Name name, CancellationToken cancellationToken)
    {
        return Shows(name, true) ? name : (await Find(name, cancellationToken))?.Name;
    }

    public bool Shows(Name name, bool isRegional)
    {
        return Places.Of(name, isRegional) is not { IsCountry: false } || ShowsPlaces;
    }

    public CommunityOnRecord[] ReadBy(Guid? reader, IEnumerable<CommunityOnRecord> all)
    {
        return all.Where(community => (community.People.Place != null || !community.People.IsRegional) &&
                                      Shows(community.People.Name, community.People.IsRegional) &&
                                      (community.Privacy != CommunityPrivacyType.Private ||
                                       community.People.Find(reader) != null)).ToArray();
    }

    public CommunityOverviewRecord[] Shown(IEnumerable<CommunityOverviewRecord> all)
    {
        return all.Where(community => Shows(community.CommunityName, community.IsRegional)).ToArray();
    }

    private async Task<Community?> Find(Name name, bool showsPlaces, CancellationToken cancellationToken)
    {
        var community = await communities.GetCommunityByName(name, cancellationToken);
        return community?.Place is { IsCountry: false } && !showsPlaces
            ? await communities.GetCommunityByName(PlayersCommunity.NamedLike(name), cancellationToken)
            : community;
    }
}

using MediatR;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Communities.Application;

internal sealed class ActivityEverywhereHandler(
    ActivityPictures pictures,
    ICommunityRepository communities,
    CommunityFinder finder,
    ICurrentUserAccessor currentUser,
    IPlayerStatsReader playerStats)
    : IRequestHandler<GetActivityEverywhereQuery, ActivityEverywhereRecord>
{
    private static readonly IReadOnlyDictionary<string, int> NoPlaces = new Dictionary<string, int>();

    public async Task<ActivityEverywhereRecord> Handle(GetActivityEverywhereQuery request,
        CancellationToken cancellationToken)
    {
        var reader = currentUser.IsLoggedIn ? currentUser.User.Id : (Guid?)null;
        var pictureRead = pictures.Get(request.Mix, cancellationToken);
        var everybodyRead = communities.GetEverybody(cancellationToken);
        var statsRead = reader != null && request.Mix.HasPumbility()
            ? playerStats.GetEveryonesStats(request.Mix, cancellationToken)
            : null;
        var picture = await pictureRead;
        var everybody = finder.ReadBy(reader, await everybodyRead);
        var stats = statsRead == null
            ? new Dictionary<Guid, PlayerStatsRecord>()
            : (await statsRead).Select(player => player.Ratings).ToDictionary(ratings => ratings.UserId);
        var showsPlaces = finder.ShowsPlaces;

        return new ActivityEverywhereRecord(picture.Today,
            everybody.Select(community => Tell(community, picture, reader, stats, showsPlaces)).ToArray(),
            showsPlaces ? picture.NotSet : null);
    }

    private static CommunityActivityRecord Tell(CommunityOnRecord community, ActivityPicture picture, Guid? reader,
        IReadOnlyDictionary<Guid, PlayerStatsRecord> stats, bool showsPlaces)
    {
        var people = community.People;
        var you = people.Find(reader);
        var atHome = people.Members.Where(people.IsAtHome).ToArray();
        var seen = atHome.Where(member => people.IsSeenBy(reader, member)).ToArray();
        var youLiveThere = you != null && people.IsAtHome(you);

        return new CommunityActivityRecord(community.Id, people.Name, people.Place, community.Privacy,
            picture.Communities.GetValueOrDefault(community.Id) ??
            new CountedPlayersRecord(atHome.Length, ActivityCounter.Nothing),
            seen.Length,
            people.Place == null
                ? 0
                : people.Members.Count(member => !people.IsAtHome(member) && people.IsSeenBy(reader, member)),
            people.Place != null || people.IsWorld ? NoPlaces : ByPlace(seen, showsPlaces),
            picture.LastPlayedBy(seen),
            you?.Role,
            people.Place != null && you != null && !youLiveThere,
            youLiveThere && !people.IsWorld
                ? CommunityBoard.PlaceOf(you!.UserId, atHome.Where(member => stats.ContainsKey(member.UserId))
                    .Select(member => stats[member.UserId]))
                : null);
    }

    private static IReadOnlyDictionary<string, int> ByPlace(IEnumerable<CommunityPerson> people, bool showsPlaces)
    {
        return people.SelectMany(person => person.Homes)
            .Where(home => Places.Named(home) is { } place && (place.IsCountry || showsPlaces))
            .GroupBy(home => home)
            .ToDictionary(home => home.Key, home => home.Count());
    }
}

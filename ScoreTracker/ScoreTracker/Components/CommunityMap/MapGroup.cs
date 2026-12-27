using System.Web;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Components.CommunityMap;

public sealed record MapGroup(string Key, string Name, GroupKind Kind, CountedPlayersRecord Counted)
{
    public const string WorldKey = "world";
    public const string NotSetKey = "not-set";

    private const string World = "World";

    public CommunityActivityRecord? Community { get; init; }

    public string? Flag { get; init; }

    public bool IsYourHome { get; init; }

    public IReadOnlyList<MapGroup> Inside { get; init; } = [];

    public Place? Place => Community?.Place;

    public bool IsPlace => Place != null;

    public bool IsYourOwn => Kind == GroupKind.Community && Community!.YourRole != null;

    public bool IsYourGuestPlace => Community is { YouAreAGuest: true };

    public bool CanBeJoined => Kind != GroupKind.World && !IsYourHome &&
                               Community is { YourRole: null, Privacy: CommunityPrivacyType.Public };

    public bool CanBeLeft => (IsYourGuestPlace || IsYourOwn) && Community!.YourRole != CommunityRole.Creator;

    public string? Ranking => Community == null ? null : RankingOf(Community.Name);

    public static string RankingOf(string community)
    {
        return $"/Community/Leaderboard?CommunityName={HttpUtility.UrlEncode(community)}";
    }

    public static MapGroup Of(CommunityActivityRecord community, string worldsName, string? flag, User? reader)
    {
        if (community.Place is { } place)
        {
            var isYourHome = reader?.LivesIn(place) == true;
            return new MapGroup(place.Name, PlaceSigns.NameOf(place), place.Kind switch
            {
                PlaceKind.BigRegion => GroupKind.BigRegion,
                PlaceKind.State => GroupKind.State,
                _ => GroupKind.Country
            }, WithYou(community.Counted, isYourHome)) { Community = community, Flag = flag, IsYourHome = isYourHome };
        }

        return community.Name == World
            ? new MapGroup(WorldKey, worldsName, GroupKind.World, community.Counted) { Community = community }
            : new MapGroup(community.CommunityId.ToString("N"), community.Name, GroupKind.Community, community.Counted)
                { Community = community };
    }

    public static CountedPlayersRecord WithYou(CountedPlayersRecord counted, bool areYouThere)
    {
        return areYouThere && counted.Players == 0 ? counted with { Players = 1 } : counted;
    }
}

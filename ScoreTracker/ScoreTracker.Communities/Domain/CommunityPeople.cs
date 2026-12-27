using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Domain;

internal sealed record CommunityPerson(Guid UserId, CommunityRole Role, bool IsPublic, string? Country, UsState? State)
{
    public IReadOnlyList<string> Homes { get; } = Places.LivedIn(Country, State);

    public bool IsOnTheMap => Country != null && Places.Named(Country) != null;
}

internal sealed record CommunityPeople(Name Name, bool IsRegional, IReadOnlyList<CommunityPerson> Members)
{
    private readonly HashSet<Guid> _memberIds = Members.Select(member => member.UserId).ToHashSet();

    public Place? Place { get; } = Places.Of(Name, IsRegional);

    public bool IsWorld => SystemCommunities.IsSystem(Name, false);

    public static CommunityPeople Of(Community community, IEnumerable<User> members)
    {
        return new CommunityPeople(community.Name, community.IsRegional, members
            .Where(user => community.MemberIds.Contains(user.Id))
            .Select(user => new CommunityPerson(user.Id, community.RoleOf(user.Id) ?? CommunityRole.Member,
                user.IsPublic, user.Country?.ToString(), user.State))
            .ToArray());
    }

    public CommunityPerson? Find(Guid? reader)
    {
        return Members.FirstOrDefault(member => member.UserId == reader);
    }

    public bool IsAtHome(CommunityPerson member)
    {
        if (Place is { } place) return member.Homes.Contains(place.Name);
        return !IsWorld || member.IsOnTheMap;
    }

    public bool IsSeenBy(Guid? reader, CommunityPerson member)
    {
        return member.IsPublic || member.UserId == reader ||
               (!IsWorld && reader is { } id && _memberIds.Contains(id));
    }
}

internal sealed record CommunityOnRecord(Guid Id, CommunityPrivacyType Privacy, CommunityPeople People);

using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models;

public sealed record User(
    Guid Id,
    Name Name,
    bool IsPublic,
    Name? GameTag,
    Uri ProfileImage,
    Name? Country,
    bool IsContentLocked = false,
    DateTimeOffset ClaimsInvalidatedAt = default,
    Uri? ImportedProfileImage = null,
    bool AvatarIsPinned = false,
    UsState? State = null)
{
    private static readonly Guid DrMurlocGuid = Guid.Parse("E38954C4-B1B1-418A-93F6-C4B25C98B713");

    public bool IsAdmin => Id == DrMurlocGuid;

    public User LivingIn(Name? country, UsState? state)
    {
        return this with { Country = country, State = country?.ToString() == Places.UnitedStates ? state : null };
    }

    public bool LivesIn(Place place)
    {
        return Places.LivedIn(Country, State).Contains(place.Name);
    }
}
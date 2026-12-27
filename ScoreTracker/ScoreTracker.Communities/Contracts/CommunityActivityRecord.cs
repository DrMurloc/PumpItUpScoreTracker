using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ActivityEverywhereRecord(
    DateOnly Today,
    IReadOnlyList<CommunityActivityRecord> Communities,
    CountedPlayersRecord? NotSet);

[ExcludeFromCodeCoverage]
public sealed record CountedPlayersRecord(int Players, ActivityRecord Activity);

[ExcludeFromCodeCoverage]
public sealed record CommunityActivityRecord(
    Guid CommunityId,
    Name Name,
    Place? Place,
    CommunityPrivacyType Privacy,
    CountedPlayersRecord Counted,
    int Seen,
    int GuestsSeen,
    IReadOnlyDictionary<string, int> SeenByPlace,
    DateTimeOffset? LastPlayedAt,
    CommunityRole? YourRole,
    bool YouAreAGuest,
    BoardPlaceRecord? YourPlace);

[ExcludeFromCodeCoverage]
public sealed record BoardPlaceRecord(int Place, int Of);

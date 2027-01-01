using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Domain;

internal interface ICommunityHighlightRepository
{
    Task AddForUserCommunities(Guid eventId, Guid userId, MixEnum mix, DateTimeOffset occurredAt,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> GetVisibleEventIds(Guid requestingUserId,
        IReadOnlyCollection<Name> communityNames, bool showsPlaces, MixEnum mix, int take, CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> GetEventsSharedWith(Guid reader, IReadOnlyCollection<Guid> winners, MixEnum mix,
        DateTimeOffset since, CancellationToken cancellationToken);

    Task<int> PurgeBefore(DateTimeOffset cutoff, CancellationToken cancellationToken);
}

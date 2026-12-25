using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface ICommunityReader
{
    Task<IEnumerable<CommunityOverviewRecord>> GetUserCommunities(Guid userId,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<Guid>> GetMembers(Name communityName, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Name, IReadOnlyList<Guid>>> GetUserCommunityMembers(Guid userId,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<OwnedCommunityRecord>> GetOwnedCommunities(Guid userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlayerMadeCommunity>> GetPlayerMadeCommunities(Guid? userId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, Name>> GetNamesReadBy(Guid? viewerId, IReadOnlyCollection<Guid> communityIds,
        CancellationToken cancellationToken = default);
}

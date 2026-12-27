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

    Task<IReadOnlyList<PlayerMadeCommunity>> GetPlayerMadeCommunities(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReadableCommunity>> GetPlayerMadeCommunitiesReadBy(Guid? viewerId,
        CancellationToken cancellationToken = default);
}

using ScoreTracker.Communities.Contracts;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Domain
{
    internal interface ICommunityRepository
    {
        Task<Name?> GetCommunityByInviteCode(Guid inviteCode, CancellationToken cancellationToken);

        Task SaveCommunity(Community community, CancellationToken cancellationToken);

        Task<bool> AddMembership(Name communityName, Guid userId, CancellationToken cancellationToken);

        Task RemoveMembership(Name communityName, Guid userId, CancellationToken cancellationToken);

        Task<Guid?> DeleteCommunity(Name communityName, CancellationToken cancellationToken);

        Task<IEnumerable<CommunityMemberRecord>> GetRoster(Name communityName, CancellationToken cancellationToken);

        Task<IEnumerable<MyCommunityRoleRecord>> GetUserRoles(Guid userId, CancellationToken cancellationToken);

        Task<IEnumerable<CommunityMemberRoleRecord>> GetMemberRoles(Guid communityId,
            CancellationToken cancellationToken);

        Task<IReadOnlyDictionary<Guid, Name>> GetCommunityNames(IReadOnlyCollection<Guid> communityIds,
            CancellationToken cancellationToken);

        Task<IEnumerable<CommunityCompetitiveRangeRecord>> GetCompetitiveRanges(MixEnum mix,
            CancellationToken cancellationToken);

        Task<IEnumerable<CommunityOverviewRecord>> GetCommunities(Guid userId, CancellationToken cancellationToken);
        Task<IEnumerable<CommunityOverviewRecord>> GetPublicCommunities(CancellationToken cancellationToken);

        Task<IEnumerable<CommunityLeaderboardRecord>> GetLeaderboard(MixEnum mix, Name communityName,
            CancellationToken cancellationToken);

        Task<Community?> GetCommunityByName(Name communityName, CancellationToken cancellationToken);

        Task<Name?> FindPlace(string place, CancellationToken cancellationToken);

        Task<bool> IsNamedLikeAPlace(Name name, CancellationToken cancellationToken);

        Task FillBigRegions(CancellationToken cancellationToken);

        Task GivePlacesTheirNames(CancellationToken cancellationToken);

        Task<Guid?> GetCommunityId(Name communityName, CancellationToken cancellationToken);

        Task<IReadOnlyList<ChannelCommunityInfo>> GetChannelCommunities(ulong channelId,
            CancellationToken cancellationToken);

        Task<int> CountNonRegionalCommunities(CancellationToken cancellationToken);

        Task<IReadOnlyList<CommunityOnRecord>> GetEverybody(CancellationToken cancellationToken);
    }
}

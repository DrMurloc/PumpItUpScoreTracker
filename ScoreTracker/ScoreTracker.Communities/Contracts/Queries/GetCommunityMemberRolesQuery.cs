namespace ScoreTracker.Communities.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetCommunityMemberRolesQuery(Guid CommunityId)
    : IQuery<IEnumerable<CommunityMemberRoleRecord>>;

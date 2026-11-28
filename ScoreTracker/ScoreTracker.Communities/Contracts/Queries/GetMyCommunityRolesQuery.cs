namespace ScoreTracker.Communities.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMyCommunityRolesQuery : IQuery<IEnumerable<MyCommunityRoleRecord>>;

using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMyCommunityRoleQuery(Name CommunityName) : IQuery<CommunityRoleRecord>;

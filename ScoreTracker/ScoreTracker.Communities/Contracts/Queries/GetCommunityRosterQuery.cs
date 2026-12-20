using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetCommunityRosterQuery(Name CommunityName) : IQuery<IEnumerable<CommunityMemberRecord>>;

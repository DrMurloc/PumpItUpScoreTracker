using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetCommunityMembersQuery(Name CommunityName) : IQuery<IEnumerable<Guid>>
{
}

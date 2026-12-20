using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetCommunityPlayCountsQuery(Name CommunityName, MixEnum Mix)
    : IQuery<IReadOnlyDictionary<Guid, int>>;

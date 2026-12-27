using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetLatestSessionsQuery(MixEnum Mix, Name? CommunityName = null)
    : IQuery<IReadOnlyList<LatestSessionRecord>>;

using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetCommunityCompetitiveRangesQuery(MixEnum Mix)
    : IQuery<IEnumerable<CommunityCompetitiveRangeRecord>>;

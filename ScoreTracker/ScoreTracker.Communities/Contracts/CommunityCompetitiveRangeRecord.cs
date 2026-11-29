using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts;

[ExcludeFromCodeCoverage]
public sealed record CommunityCompetitiveRangeRecord(
    Name CommunityName,
    double? SinglesMin,
    double? SinglesMax,
    double? DoublesMin,
    double? DoublesMax);

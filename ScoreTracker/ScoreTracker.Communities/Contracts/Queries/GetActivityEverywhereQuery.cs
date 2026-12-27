using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Communities.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetActivityEverywhereQuery(MixEnum Mix) : IQuery<ActivityEverywhereRecord>;

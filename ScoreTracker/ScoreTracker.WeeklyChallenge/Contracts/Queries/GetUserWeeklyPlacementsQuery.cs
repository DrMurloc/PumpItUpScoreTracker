using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.WeeklyChallenge.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetUserWeeklyPlacementsQuery(Guid UserId, MixEnum Mix, IReadOnlyList<Guid> ChartIds)
    : IQuery<IEnumerable<WeeklyPlacementRecord>>;

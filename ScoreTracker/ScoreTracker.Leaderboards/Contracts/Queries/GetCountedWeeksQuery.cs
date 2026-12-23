using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetCountedWeeksQuery(MixEnum Mix, Guid UserId) : IQuery<IReadOnlyList<CountedWeek>>;

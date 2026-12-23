using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetCountedDaysQuery(MixEnum Mix, Guid UserId) : IQuery<IReadOnlyList<CountedDay>>;

using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetStreakPlaysQuery(MixEnum Mix, Guid UserId) : IQuery<IReadOnlyList<StreakPlay>>;

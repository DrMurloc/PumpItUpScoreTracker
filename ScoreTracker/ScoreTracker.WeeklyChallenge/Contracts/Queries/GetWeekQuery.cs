using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.WeeklyChallenge.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetWeekQuery(MixEnum Mix, Guid? UserId = null, DateOnly? Week = null) : IQuery<WeekView>;

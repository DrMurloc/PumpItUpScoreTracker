using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.WeeklyChallenge.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetWeekQuery(MixEnum Mix, Guid? UserId = null, DateOnly? Week = null, Name? Country = null) : IQuery<WeekView>;

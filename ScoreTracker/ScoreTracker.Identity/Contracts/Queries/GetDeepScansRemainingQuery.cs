using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Identity.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetDeepScansRemainingQuery(Guid UserId) : IQuery<int>;

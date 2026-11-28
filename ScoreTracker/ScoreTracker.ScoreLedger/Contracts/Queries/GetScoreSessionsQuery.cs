using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetScoreSessionsQuery(Guid UserId) : IQuery<IReadOnlyList<ScoreSessionRecord>>;

using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetScoreSessionUndoChangesQuery(Guid UserId, Guid SessionId)
    : IQuery<IReadOnlyList<ScoreSessionUndoChange>?>;

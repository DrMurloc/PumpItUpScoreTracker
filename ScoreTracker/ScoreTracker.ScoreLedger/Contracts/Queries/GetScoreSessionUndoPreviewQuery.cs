using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetScoreSessionUndoPreviewQuery(Guid UserId, Guid SessionId)
    : IQuery<ScoreSessionUndoPreview?>;

using MediatR;

namespace ScoreTracker.ScoreLedger.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record UndoScoreSessionCommand(Guid UserId, Guid SessionId, bool ForgetCredential = false)
    : IRequest<ScoreSessionUndoResult>;

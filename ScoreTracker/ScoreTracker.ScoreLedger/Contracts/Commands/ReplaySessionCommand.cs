using MediatR;

namespace ScoreTracker.ScoreLedger.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record ReplaySessionCommand(Guid UserId, Guid SessionId, bool Announce = true) : IRequest<int>;

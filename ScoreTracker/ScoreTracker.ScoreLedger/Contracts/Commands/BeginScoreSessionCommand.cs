using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record BeginScoreSessionCommand(
    Guid UserId,
    MixEnum Mix,
    string Source,
    string? AccountTag = null,
    string? CardId = null) : IRequest<Guid>;

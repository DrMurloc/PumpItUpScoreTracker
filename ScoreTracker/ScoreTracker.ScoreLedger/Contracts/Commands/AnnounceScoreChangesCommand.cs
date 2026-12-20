using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record AnnounceScoreChangesCommand(
    Guid UserId,
    MixEnum Mix,
    Guid SessionId,
    IReadOnlyList<ScoreSaveResult> Saves,
    IReadOnlyList<string>? TitlesFound = null) : IRequest;

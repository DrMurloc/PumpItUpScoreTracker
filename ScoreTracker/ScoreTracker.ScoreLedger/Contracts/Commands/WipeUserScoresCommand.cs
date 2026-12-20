using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record WipeUserScoresCommand(
    Guid UserId,
    IReadOnlyCollection<MixEnum> Mixes,
    ScoreDeletionItems Items) : IRequest
{
}

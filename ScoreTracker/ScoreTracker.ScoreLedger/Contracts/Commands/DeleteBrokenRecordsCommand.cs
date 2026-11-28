using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record DeleteBrokenRecordsCommand(
    Guid UserId,
    IReadOnlyCollection<MixEnum> Mixes) : IRequest<int>;

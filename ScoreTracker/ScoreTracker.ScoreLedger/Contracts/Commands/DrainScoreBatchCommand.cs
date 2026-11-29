using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record DrainScoreBatchCommand(Guid UserId, MixEnum Mix) : IRequest;

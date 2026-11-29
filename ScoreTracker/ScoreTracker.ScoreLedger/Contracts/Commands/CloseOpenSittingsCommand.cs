using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record CloseOpenSittingsCommand(Guid UserId, MixEnum Mix) : IRequest;

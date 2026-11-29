using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record ClaimScoreBatchCommand(Guid UserId, MixEnum Mix) : IRequest<IReadOnlyList<ScoreSaveResult>>;

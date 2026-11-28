using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record WarmBoardScoresCommand(MixEnum Mix) : IRequest;

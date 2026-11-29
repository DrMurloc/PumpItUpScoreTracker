using MediatR;

namespace ScoreTracker.OfficialMirror.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record ResolveMissingChartCommand(int Id) : IRequest;

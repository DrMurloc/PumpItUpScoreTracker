using MediatR;

namespace ScoreTracker.Operations.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record PressCommand(string Button, params object[] Messages) : IRequest<Guid>;

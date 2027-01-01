using MediatR;

namespace ScoreTracker.Operations.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record HideRunCommand(Guid Run) : IRequest;

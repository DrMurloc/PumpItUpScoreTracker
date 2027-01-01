using MediatR;

namespace ScoreTracker.Operations.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record ShowAgainCommand(IReadOnlyCollection<string> Keys) : IRequest;

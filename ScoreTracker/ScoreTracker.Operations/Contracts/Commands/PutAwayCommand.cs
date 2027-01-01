using MediatR;

namespace ScoreTracker.Operations.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record PutAwayCommand(string Key, double Amount) : IRequest;

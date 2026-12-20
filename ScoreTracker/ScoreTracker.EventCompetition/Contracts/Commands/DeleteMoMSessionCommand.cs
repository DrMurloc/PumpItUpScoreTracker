using MediatR;

namespace ScoreTracker.EventCompetition.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record DeleteMoMSessionCommand(Guid SessionId) : IRequest;

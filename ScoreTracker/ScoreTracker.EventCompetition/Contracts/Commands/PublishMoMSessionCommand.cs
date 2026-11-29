using MediatR;

namespace ScoreTracker.EventCompetition.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record PublishMoMSessionCommand(Guid SessionId) : IRequest;

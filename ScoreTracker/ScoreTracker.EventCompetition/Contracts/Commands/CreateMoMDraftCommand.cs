using MediatR;

namespace ScoreTracker.EventCompetition.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record CreateMoMDraftCommand(Guid BoardId) : IRequest<Guid>;

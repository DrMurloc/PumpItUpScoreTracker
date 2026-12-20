using MediatR;

namespace ScoreTracker.EventCompetition.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record SetMoMDraftVideoCommand(Guid SessionId, string? Url) : IRequest<bool>;

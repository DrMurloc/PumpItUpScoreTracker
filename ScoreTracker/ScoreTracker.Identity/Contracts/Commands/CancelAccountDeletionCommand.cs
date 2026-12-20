using MediatR;

namespace ScoreTracker.Identity.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record CancelAccountDeletionCommand(Guid UserId) : IRequest;

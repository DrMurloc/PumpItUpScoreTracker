using MediatR;

namespace ScoreTracker.Identity.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record RequestAccountDeletionCommand(Guid UserId) : IRequest<AccountDeletionResult>;

using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Identity.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPendingAccountDeletionQuery(Guid UserId) : IQuery<PendingAccountDeletion?>;

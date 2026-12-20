using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Identity.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetAccountDeletionBlockersQuery(Guid UserId)
    : IQuery<IReadOnlyList<OwnedCommunityRecord>>;

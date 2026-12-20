using ScoreTracker.Domain.Records;

namespace ScoreTracker.Domain.Events;

[ExcludeFromCodeCoverage]
public sealed record ContributionsDeletionRequestedEvent(Guid UserId, ContributionDeletionItems Items);

namespace ScoreTracker.Identity.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PendingAccountDeletion(DateTimeOffset RequestedAt, DateTimeOffset PurgeAfter);

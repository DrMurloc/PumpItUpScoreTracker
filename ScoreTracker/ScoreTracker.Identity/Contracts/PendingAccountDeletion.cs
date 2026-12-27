namespace ScoreTracker.Identity.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PendingAccountDeletion(DateTimeOffset RequestedAt, DateTimeOffset PurgeAfter)
{
    public static readonly TimeSpan GracePeriod = TimeSpan.FromDays(7);
}

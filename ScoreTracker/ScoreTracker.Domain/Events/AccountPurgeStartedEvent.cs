namespace ScoreTracker.Domain.Events;

[ExcludeFromCodeCoverage]
public sealed record AccountPurgeStartedEvent(Guid RetiredUserId)
{
}

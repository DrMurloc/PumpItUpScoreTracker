namespace ScoreTracker.Identity.Contracts.Events;

[ExcludeFromCodeCoverage]
public sealed record AccountsMergedEvent(Guid SurvivorUserId, Guid RetiredUserId)
{
}

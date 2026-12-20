namespace ScoreTracker.Identity.Contracts.Events;

[ExcludeFromCodeCoverage]
public sealed record ExternalLoginAddedEvent(Guid UserId, string LoginProviderName);

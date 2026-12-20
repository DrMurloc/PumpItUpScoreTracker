namespace ScoreTracker.Identity.Contracts.Events;

[ExcludeFromCodeCoverage]
public sealed record ExternalLoginRemovedEvent(Guid UserId, string LoginProviderName);

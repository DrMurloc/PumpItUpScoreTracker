namespace ScoreTracker.EventCompetition.Contracts.Events;

[ExcludeFromCodeCoverage]
public sealed record MoMSessionPublishedEvent(Guid SessionId, Guid BoardId, Guid UserId,
    DateTimeOffset PublishedAt);

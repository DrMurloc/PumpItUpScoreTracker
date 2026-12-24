namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record PlayerMadeCommunity(Guid Id, IReadOnlyList<Guid> Members);

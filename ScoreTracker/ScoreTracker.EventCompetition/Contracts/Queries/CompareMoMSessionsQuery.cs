namespace ScoreTracker.EventCompetition.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record CompareMoMSessionsQuery(Guid SessionId, Guid OtherSessionId) : IQuery<MoMComparison?>;

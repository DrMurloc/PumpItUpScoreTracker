namespace ScoreTracker.EventCompetition.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMoMSessionQuery(Guid SessionId, Guid? ViewerId = null) : IQuery<MoMSessionView?>;

namespace ScoreTracker.EventCompetition.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMoMBoardLocatorQuery(Guid BoardId) : IQuery<MoMBoardLocator?>;

namespace ScoreTracker.Identity.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record SearchPlayersQuery(string Term, int Take = 10) : IQuery<IReadOnlyList<PlayerSearchHit>>;

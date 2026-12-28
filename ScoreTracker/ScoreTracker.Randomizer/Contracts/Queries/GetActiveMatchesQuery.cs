namespace ScoreTracker.Randomizer.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetActiveMatchesQuery(IReadOnlyList<Guid> Tournaments) : IQuery<IReadOnlyList<ActiveMatches>>;
}

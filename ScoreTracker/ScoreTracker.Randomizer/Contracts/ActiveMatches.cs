namespace ScoreTracker.Randomizer.Contracts
{
    [ExcludeFromCodeCoverage]
    public sealed record ActiveMatches(Guid TournamentId, int Count, DateTimeOffset LastChange);
}

namespace ScoreTracker.EventCompetition.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetTournamentNameQuery(Guid TournamentId) : IQuery<string?>;
}

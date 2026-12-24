namespace ScoreTracker.Domain.SecondaryPorts;

public interface IScoreLeftoverReader
{
    Task<IReadOnlySet<Guid>> GetAccountsWithScores(IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default);
}

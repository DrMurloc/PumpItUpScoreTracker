namespace ScoreTracker.Domain.SecondaryPorts;

public interface IScoreLeftoverReader
{
    Task<bool> HasScores(Guid userId, CancellationToken cancellationToken = default);
}

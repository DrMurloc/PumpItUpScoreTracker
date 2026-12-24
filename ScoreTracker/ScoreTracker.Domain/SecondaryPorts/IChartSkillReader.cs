namespace ScoreTracker.Domain.SecondaryPorts;

public interface IChartSkillReader
{
    Task<IReadOnlyDictionary<Guid, decimal>> GetBracketShares(CancellationToken cancellationToken = default);
}

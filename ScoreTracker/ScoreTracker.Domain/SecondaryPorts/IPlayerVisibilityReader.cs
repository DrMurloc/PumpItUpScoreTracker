using ScoreTracker.Domain.Models;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IPlayerVisibilityReader
{
    Task<PlayerAudience> GetAudience(Guid? viewerId, CancellationToken cancellationToken = default);
}

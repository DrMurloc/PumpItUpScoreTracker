using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IPlayerHistoryRepository
{
    Task WriteHistory(MixEnum mix, PlayerRatingRecord record, CancellationToken cancellationToken);

    Task<IEnumerable<PlayerRatingRecord>> GetHistory(MixEnum mix, IEnumerable<Guid> userIds,
        CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, DateTimeOffset>> GetFirstSeen(Guid? userId, CancellationToken cancellationToken);

    Task DeleteHistoryForUser(Guid userId, CancellationToken cancellationToken);
}
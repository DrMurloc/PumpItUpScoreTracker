using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IPlayerStatsReader
{
    Task<PlayerStatsRecord> GetStats(MixEnum mix, Guid userId, CancellationToken cancellationToken);

    Task<IEnumerable<PlayerStatsRecord>> GetStats(MixEnum mix, IEnumerable<Guid> userIds,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<(PlayerStatsRecord Ratings, HardmodeTotals Hardmode)>> GetEveryonesStats(MixEnum mix,
        CancellationToken cancellationToken);

    Task<IEnumerable<Guid>> GetPlayersByCompetitiveRange(MixEnum mix, ChartType? chartType, double competitiveLevel,
        double range, CancellationToken cancellationToken);

    Task<IEnumerable<Guid>> GetPlayersByPoolOfType(MixEnum mix, ChartType chartType, double minimumPool,
        double maximumPool, CancellationToken cancellationToken);

    Task<IEnumerable<Guid>> GetPlayersInPoolBand(MixEnum mix, PumbilityPool pool, double floor, double? ceiling,
        CancellationToken cancellationToken);
}

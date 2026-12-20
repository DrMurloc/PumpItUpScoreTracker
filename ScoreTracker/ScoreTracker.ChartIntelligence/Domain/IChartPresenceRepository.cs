using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Domain;

internal sealed record ChartPresenceColumns(IReadOnlyList<ChartPresenceColumnRow> Rows, DateTimeOffset? ComputedAt);

internal interface IChartPresenceRepository
{
    Task Replace(MixEnum mix, ChartPresenceCensusResult census, DateTimeOffset computedAt,
        CancellationToken cancellationToken);

    Task<ChartPresenceColumns> GetColumns(MixEnum mix, CancellationToken cancellationToken);

    Task<IReadOnlyList<ChartPresenceRow>> GetRows(MixEnum mix, Guid chartId, CancellationToken cancellationToken);
}

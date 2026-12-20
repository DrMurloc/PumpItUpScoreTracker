using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Domain;

internal interface IFolderCohortStatsRepository
{
    Task SaveFolder(MixEnum mix, ChartType chartType, int level, IEnumerable<FolderCohortBucketRecord> buckets,
        CancellationToken cancellationToken);

    Task<IEnumerable<FolderCohortBucketRecord>> GetBuckets(MixEnum mix, ChartType chartType, int level,
        CancellationToken cancellationToken);
}

internal sealed record FolderCohortBucketRecord(int Bucket, IReadOnlyDictionary<int, int> PassHistogram);

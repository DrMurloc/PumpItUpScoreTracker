using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Domain;

internal sealed record CensusBucket(
    string Bucket,
    int Passes,
    IReadOnlyDictionary<string, int> Grades,
    IReadOnlyDictionary<string, int> Plates,
    int? CatalogTotal = null)
{
    public static CensusBucket Empty(string bucket)
    {
        return new CensusBucket(bucket, 0, new Dictionary<string, int>(), new Dictionary<string, int>());
    }
}

internal sealed record AccountCensus(
    MixEnum Mix,
    IReadOnlyDictionary<string, CensusBucket> Buckets,
    double Pumbility)
{
    public int TotalPasses => Buckets.Values.Sum(b => b.Passes);

    public CensusBucket For(string bucket)
    {
        return Buckets.TryGetValue(bucket, out var value) ? value : CensusBucket.Empty(bucket);
    }
}

internal enum CensusFindingKind
{
    Missing,

    OutOfDate,

    Extra
}

internal sealed record CensusFinding(
    string Bucket,
    CensusFindingKind Kind,
    int Count,
    string? Band = null,
    bool IsGradeBand = false);

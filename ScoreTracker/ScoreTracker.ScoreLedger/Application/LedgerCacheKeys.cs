using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Application;

internal static class LedgerCacheKeys
{
    public static string LimboCharts(MixEnum mix)
    {
        return CacheKeys.Mix("LimboCharts", mix);
    }

    public static readonly TimeSpan LimboChartsTtl = TimeSpan.FromMinutes(5);

    public static string LimboBoard(MixEnum mix, Guid chartId)
    {
        return CacheKeys.Mix("LimboBoard", mix, chartId);
    }

    public static readonly TimeSpan LimboBoardTtl = TimeSpan.FromHours(24);

    public static string StageBreaks(MixEnum mix, Guid chartId)
    {
        return CacheKeys.Mix("StageBreaks", mix, chartId);
    }

    public static readonly TimeSpan StageBreaksTtl = TimeSpan.FromMinutes(5);
}

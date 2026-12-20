using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Application;

internal static class OfficialCacheKeys
{
    public static string SnapshotStats(MixEnum mix, int snapshotId, bool supplemented)
    {
        return CacheKeys.Mix("OfficialSnapshotStats", mix, snapshotId, Reading(supplemented));
    }

    public static string WhatItTakes(MixEnum mix, string type, int snapshotId)
    {
        return CacheKeys.Mix("OfficialWhatItTakes", mix, type, snapshotId);
    }

    public static readonly string[] WhatItTakesTypes = { "All", "Singles", "Doubles" };

    public static readonly bool[] Readings = { false, true };

    private static string Reading(bool supplemented) => supplemented ? "supp" : "official";
}

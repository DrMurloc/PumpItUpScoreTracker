using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Domain;

internal static class HardmodeCut
{
    public const int PoolSize = 50;

    public const int FlatCut = 25;

    public const int TinyFolder = 4;

    public const int MinimumLevel = 14;

    public static bool IsOffered(int level)
    {
        return level >= MinimumLevel;
    }

    public static int SlotWeight(int slot)
    {
        return PoolSize + 1 - slot;
    }

    public static int CutSize(int folderSize, int unheld)
    {
        if (folderSize <= 0) return 0;
        if (folderSize <= TinyFolder) return Math.Max(1, Math.Min(unheld, folderSize));
        return Math.Max(Math.Min(FlatCut, folderSize / 4), Math.Min(unheld, folderSize));
    }

    public static IReadOnlyList<HardmodeCandidate> InCutOrder(IEnumerable<HardmodeCandidate> folder)
    {
        return folder
            .OrderBy(c => c.Points)
            .ThenByDescending(c => c.ScoringLevel ?? c.Level)
            .ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static IReadOnlyList<HardmodeCandidate> Qualifying(IEnumerable<HardmodeCandidate> folder)
    {
        var ordered = InCutOrder(folder);
        var unheld = ordered.Count(c => c.Holders == 0);
        return ordered.Take(CutSize(ordered.Count, unheld)).ToArray();
    }

    public static int MostHeldSize(int folderSize)
    {
        return folderSize <= 0 ? 0 : Math.Min(FlatCut, folderSize / 4);
    }

    public static IReadOnlyList<HardmodeCandidate> MostHeld(IEnumerable<HardmodeCandidate> folder)
    {
        var all = folder as IReadOnlyCollection<HardmodeCandidate> ?? folder.ToArray();
        var hard = Qualifying(all).Select(c => c.ChartId).ToHashSet();
        return all
            .Where(c => c.Holders > 0 && !hard.Contains(c.ChartId))
            .OrderByDescending(c => c.Points)
            .ThenBy(c => c.ScoringLevel ?? c.Level)
            .ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .Take(MostHeldSize(all.Count))
            .ToArray();
    }
}

internal sealed record HardmodeCandidate(Guid ChartId, string Name, ChartType ChartType, int Level,
    double? ScoringLevel, double Points, int Holders);

using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record MixDiffRecord(
    MixEnum From,
    MixEnum To,
    IReadOnlyList<MixDiffMoveRecord> Rerated,
    IReadOnlyList<MixDiffSongRecord> ArrivedSongs,
    IReadOnlyList<MixDiffSongRecord> DepartedSongs,
    IReadOnlyList<Chart> AddedCharts,
    IReadOnlyList<Chart> RemovedCharts,
    IReadOnlyList<MixDiffMoveRecord> Restepped,
    bool NoteCountsTracked = false,
    int NoteCountsUnknown = 0)
{
    public static MixDiffRecord Empty(MixEnum from, MixEnum to)
    {
        return new MixDiffRecord(from, to, Array.Empty<MixDiffMoveRecord>(), Array.Empty<MixDiffSongRecord>(),
            Array.Empty<MixDiffSongRecord>(), Array.Empty<Chart>(), Array.Empty<Chart>(),
            Array.Empty<MixDiffMoveRecord>());
    }

    public bool IsEmpty => Rerated.Count == 0 && ArrivedSongs.Count == 0 && DepartedSongs.Count == 0
                           && AddedCharts.Count == 0 && RemovedCharts.Count == 0;

    public int ChartsArrived => ArrivedSongs.Sum(s => s.Charts.Count) + AddedCharts.Count;
    public int ChartsDeparted => DepartedSongs.Sum(s => s.Charts.Count) + RemovedCharts.Count;
    public int RatedHarder => Rerated.Count(m => m.Delta > 0);
    public int RatedEasier => Rerated.Count(m => m.Delta < 0);
}

[ExcludeFromCodeCoverage]
public sealed record MixDiffMoveRecord(Chart Before, Chart After)
{
    public int Delta => After.Level - Before.Level;

    public int? NoteDelta => Before.NoteCount != null && After.NoteCount != null
        ? After.NoteCount.Value - Before.NoteCount.Value
        : null;
}

[ExcludeFromCodeCoverage]
public sealed record MixDiffSongRecord(Song Song, IReadOnlyList<Chart> Charts);

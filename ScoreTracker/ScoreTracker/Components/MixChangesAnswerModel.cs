using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Components;

public enum MixChangeVerdict
{
    Moved,

    Unchanged,

    Arrived,

    Departed,

    SongMoved,

    SongUnchanged
}

public sealed record MixChangesAnswerModel(
    Song Song,
    MixChangeVerdict Verdict,
    Chart? PinnedBefore,
    Chart? PinnedAfter,
    IReadOnlyList<MixDiffMoveRecord> Moves,
    IReadOnlyList<Chart> Unchanged,
    IReadOnlyList<Chart> Gained,
    IReadOnlyList<Chart> Lost,
    int TotalCharts,
    IReadOnlyList<MixDiffMoveRecord> Restepped)
{
    public int? PinnedNoteDelta => Restepped
        .FirstOrDefault(m => PinnedAfter != null && m.After.Id == PinnedAfter.Id)?.NoteDelta;

    public static MixChangesAnswerModel For(Name name, Chart? pinned,
        IReadOnlyDictionary<Name, Chart[]> beforeBySong,
        IReadOnlyDictionary<Name, Chart[]> afterBySong)
    {
        var before = beforeBySong.TryGetValue(name, out var b) ? b : Array.Empty<Chart>();
        var after = afterBySong.TryGetValue(name, out var a) ? a : Array.Empty<Chart>();

        var beforeById = before.ToDictionary(c => c.Id);
        var afterById = after.ToDictionary(c => c.Id);

        var moves = afterById.Values
            .Where(c => beforeById.ContainsKey(c.Id) && beforeById[c.Id].Level != c.Level)
            .Select(c => new MixDiffMoveRecord(beforeById[c.Id], c))
            .OrderBy(m => m.After.Type).ThenBy(m => m.After.Level)
            .ToArray();
        var unchanged = afterById.Values
            .Where(c => beforeById.ContainsKey(c.Id) && beforeById[c.Id].Level == c.Level)
            .OrderBy(c => c.Type).ThenBy(c => c.Level)
            .ToArray();
        var gained = afterById.Values.Where(c => !beforeById.ContainsKey(c.Id))
            .OrderBy(c => c.Type).ThenBy(c => c.Level).ToArray();
        var lost = beforeById.Values.Where(c => !afterById.ContainsKey(c.Id))
            .OrderBy(c => c.Type).ThenBy(c => c.Level).ToArray();

        var pinnedBefore = pinned == null ? null : beforeById.GetValueOrDefault(pinned.Id);
        var pinnedAfter = pinned == null ? null : afterById.GetValueOrDefault(pinned.Id);

        var restepped = afterById.Values
            .Where(c => beforeById.ContainsKey(c.Id))
            .Select(c => new MixDiffMoveRecord(beforeById[c.Id], c))
            .Where(m => m.NoteDelta is not (null or 0))
            .OrderBy(m => m.After.Type).ThenBy(m => m.After.Level)
            .ToArray();

        var verdict = VerdictFor(before, after, pinnedBefore, pinnedAfter, moves.Length);
        var song = (after.FirstOrDefault() ?? before.FirstOrDefault() ?? pinned)?.Song
                   ?? new Song(name, SongType.Arcade, new Uri("about:blank"), TimeSpan.Zero, name, null);

        return new MixChangesAnswerModel(song, verdict, pinnedBefore, pinnedAfter, moves, unchanged,
            gained, lost, Math.Max(before.Length, after.Length), restepped);
    }

    private static MixChangeVerdict VerdictFor(IReadOnlyList<Chart> before, IReadOnlyList<Chart> after,
        Chart? pinnedBefore, Chart? pinnedAfter, int moveCount)
    {
        if (before.Count == 0) return MixChangeVerdict.Arrived;
        if (after.Count == 0) return MixChangeVerdict.Departed;
        if (pinnedBefore != null && pinnedAfter != null)
            return pinnedBefore.Level == pinnedAfter.Level
                ? MixChangeVerdict.Unchanged
                : MixChangeVerdict.Moved;
        return moveCount > 0 ? MixChangeVerdict.SongMoved : MixChangeVerdict.SongUnchanged;
    }
}

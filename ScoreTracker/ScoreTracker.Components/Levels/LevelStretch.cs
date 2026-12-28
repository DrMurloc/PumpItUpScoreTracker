using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components;

internal sealed record LevelStretch(IReadOnlyList<Folder> Folders, bool IsWhole, bool ReachesTheTop)
{
    public ChartType Type => First.Type;

    public Folder First => Folders[0];

    public Folder Last => Folders[^1];

    public static IReadOnlyList<LevelStretch> Of(IReadOnlySet<Folder> levels, IReadOnlyCollection<Folder> all) =>
        levels.Select(level => level.Type).Distinct().OrderBy(type => type.Category()).SelectMany(type => InOneRow(levels, all, type)).ToArray();

    private static IEnumerable<LevelStretch> InOneRow(IReadOnlySet<Folder> levels, IReadOnlyCollection<Folder> all, ChartType type)
    {
        var row = all.Concat(levels).Where(folder => folder.Type == type).Distinct().OrderBy(folder => folder.Level).ToArray();
        for (var at = 0; at < row.Length; at++)
        {
            var folders = row.Skip(at).TakeWhile(levels.Contains).ToArray();
            if (folders.Length == 0) continue;
            at += folders.Length;
            yield return new LevelStretch(folders, folders.Length == row.Length, folders.Length > 1 && at == row.Length && type != ChartType.CoOp);
        }
    }
}

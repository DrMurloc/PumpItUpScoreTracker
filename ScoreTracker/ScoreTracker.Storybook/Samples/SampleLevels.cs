using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Storybook;

public static class SampleLevels
{
    private static readonly IReadOnlyDictionary<MixEnum, (int From, int[] Charts)[]> Counts = new Dictionary<MixEnum, (int From, int[] Charts)[]>
    {
        [MixEnum.Phoenix2] =
        [
            (1, [19, 33, 97, 167, 81, 105, 161, 95, 87, 107, 123, 125, 92, 80, 152, 213, 203, 214, 183, 144, 187, 118, 71, 30, 15, 2]),
            (4, [1, 7, 17, 15, 16, 15, 35, 52, 64, 92, 73, 90, 100, 122, 193, 144, 166, 137, 148, 136, 139, 73, 40, 12, 4, 1]),
            (2, [115, 22, 6, 1])
        ],
        [MixEnum.Rise] =
        [
            (1, [5, 17, 62, 104, 53, 72, 117, 60, 56, 79, 95, 83, 72, 56, 81, 135, 150, 132, 132, 116, 107, 88, 44, 23, 11, 2]),
            (4, [1, 7, 11, 10, 15, 12, 31, 39, 50, 65, 50, 54, 60, 82, 138, 95, 106, 93, 98, 103, 82, 39, 17, 6, 1])
        ],
        [MixEnum.RiseArcade] =
        [
            (1, [7, 20, 52, 103, 49, 64, 97, 55, 48, 69, 57, 75, 54, 37, 63, 100, 112, 99, 95, 70, 85, 55, 30, 13, 9, 2]),
            (5, [4, 8, 8, 10, 11, 18, 26, 34, 51, 43, 49, 47, 56, 99, 71, 79, 62, 75, 65, 62, 34, 17, 6, 4, 1])
        ],
        [MixEnum.Phoenix] =
        [
            (1, [18, 41, 99, 159, 84, 109, 149, 95, 92, 98, 118, 112, 87, 82, 132, 189, 196, 189, 167, 135, 150, 97, 56, 23, 11, 2]),
            (4, [1, 9, 16, 15, 20, 18, 35, 51, 68, 88, 74, 86, 94, 111, 184, 129, 153, 128, 127, 125, 102, 57, 33, 8, 3, 1]),
            (2, [116, 22, 6, 1])
        ],
        [MixEnum.XX] =
        [
            (1, [33, 64, 124, 158, 86, 114, 128, 99, 94, 98, 86, 68, 58, 71, 112, 139, 166, 143, 131, 87, 86, 49, 31, 11, 5, 2]),
            (1, [1, 25, 108, 97, 54, 29, 36, 22, 34, 48, 53, 68, 59, 43, 68, 75, 89, 154, 101, 118, 91, 86, 77, 47, 28, 17, 5, 2]),
            (2, [108, 17, 4, 2])
        ]
    };

    private static readonly (int From, int[] Charts)[] ArcadeOnPhoenix2 =
    [
        (1, [19, 33, 95, 164, 81, 101, 157, 92, 83, 102, 117, 117, 87, 69, 135, 197, 188, 181, 162, 134, 153, 109, 57, 26, 11, 1]),
        (4, [0, 7, 16, 14, 16, 15, 35, 51, 61, 88, 68, 83, 92, 110, 171, 129, 147, 121, 135, 119, 124, 62, 32, 10, 3, 1]),
        (2, [113, 22, 5, 0])
    ];

    public static IReadOnlyList<FolderCount> Of(MixEnum mix) => Counted(mix, Counts[mix]).Select(each => new FolderCount(each.Folder, each.Charts, each.Charts)).ToArray();

    public static IReadOnlyList<FolderCount> ArcadeOnly() =>
        Counted(MixEnum.Phoenix2, Counts[MixEnum.Phoenix2]).Zip(Counted(MixEnum.Phoenix2, ArcadeOnPhoenix2), (all, left) => new FolderCount(all.Folder, all.Charts, left.Charts)).ToArray();

    public static readonly IReadOnlyDictionary<Folder, int> OfAStepArtist = new[]
    {
        (ChartType.Single, new[] { 3, 3, 21, 30, 7, 13, 30, 7, 5, 10, 24, 9, 3, 9, 11, 29, 13, 12, 18, 14, 13, 8, 4, 0, 1 }), (ChartType.Double, [0, 0, 0, 1, 2, 7, 4, 5, 1, 0, 3, 4, 19, 9, 8, 6, 6, 18, 6, 16, 13, 11, 12, 12, 2, 1, 1])
    }.SelectMany(side => side.Item2.Select((charts, at) => (Folder: new Folder(side.Item1, at + 1), Charts: charts))).ToDictionary(each => each.Folder, each => each.Charts);

    public static IReadOnlyCollection<Folder> Folders(MixEnum mix) => Of(mix).Select(folder => folder.Folder).ToArray();

    public static IReadOnlySet<Folder> S(int from, int to) => Span(ChartType.Single, from, to);

    public static IReadOnlySet<Folder> D(int from, int to, MixEnum mix = MixEnum.Phoenix2) => Span(ChartTypeCategory.Double.TypeOn(mix), from, to);

    public static IReadOnlySet<Folder> CoOp(int from, int to) => Span(ChartType.CoOp, from, to);

    public static IReadOnlySet<Folder> And(this IReadOnlySet<Folder> levels, IReadOnlySet<Folder> more) => levels.Concat(more).ToHashSet();

    private static HashSet<Folder> Span(ChartType type, int from, int to) => Enumerable.Range(from, to - from + 1).Select(level => new Folder(type, level)).ToHashSet();

    private static IEnumerable<(Folder Folder, int Charts)> Counted(MixEnum mix, IEnumerable<(int From, int[] Charts)> rows) =>
        rows.Zip(ChartTypeCategories.CategoriesFor(mix), (row, category) => row.Charts.Select((charts, at) => (new Folder(category.TypeOn(mix), row.From + at), charts))).SelectMany(row => row);
}

using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services;

public static class ChartListMixes
{
    private const string Everything = "All";
    private const string To = "..";
    private const int FewestInAStretch = 3;

    public static readonly IReadOnlyList<MixEnum> All = [.. Mixes.MainLine, .. Mixes.Beside];

    public static bool AreAll(IReadOnlyCollection<MixEnum>? mixes)
    {
        return mixes?.Count == All.Count;
    }

    public static MixEnum NewestOf(IReadOnlyCollection<MixEnum> mixes)
    {
        return mixes.OrderBy(mix => mix.IsBesideTheMainLine()).ThenByDescending(mix => mix.DisplayOrder()).First();
    }

    public static IReadOnlyList<MixEnum> InOrder(IReadOnlyCollection<MixEnum> mixes)
    {
        return All.Where(mixes.Contains).ToArray();
    }

    public static IReadOnlyList<MixEnum>? Read(string? written)
    {
        if (written == null) return null;
        if (written.Equals(Everything, StringComparison.OrdinalIgnoreCase)) return All;
        var mixes = written.Split(To) is [var first, var last] && Named(first) is { } one && Named(last) is { } other
            ? Between(one, other)
            : InOrder(written.Split(',').Select(Named).OfType<MixEnum>().ToArray());
        return mixes.Count == 0 ? null : mixes;
    }

    public static string? Write(IReadOnlyList<MixEnum>? mixes)
    {
        if (mixes == null) return null;
        if (AreAll(mixes)) return Everything;
        return mixes.Count >= FewestInAStretch && AreNeighbors(mixes)
            ? $"{ChartSlugs.MixSlug(mixes[0])}{To}{ChartSlugs.MixSlug(mixes[^1])}"
            : string.Join(',', mixes.Select(ChartSlugs.MixSlug));
    }

    public static string NameOfTheFile(IReadOnlyList<MixEnum> mixes)
    {
        var those = mixes.Count == 1 ? ChartSlugs.MixSlug(mixes[0])
            : AreAll(mixes) ? "all-mixes"
            : AreNeighbors(mixes) ? $"{ChartSlugs.MixSlug(mixes[0])}_to_{ChartSlugs.MixSlug(mixes[^1])}"
            : $"{mixes.Count}-mixes";
        return $"charts_{those}.csv";
    }

    public static bool AreNeighbors(IReadOnlyList<MixEnum> mixes)
    {
        return Between(mixes[0], mixes[^1]).SequenceEqual(mixes);
    }

    private static IReadOnlyList<MixEnum> Between(MixEnum one, MixEnum other)
    {
        var places = All.Index().Where(mix => mix.Item == one || mix.Item == other).Select(mix => mix.Index).ToArray();
        return All.Skip(places[0]).Take(places[^1] - places[0] + 1).ToArray();
    }

    private static MixEnum? Named(string slug)
    {
        return ChartSlugs.TryParseMixSlug(slug.Trim(), out var mix) ? mix : null;
    }
}

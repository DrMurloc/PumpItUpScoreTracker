using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

internal static class SongWords
{
    private static readonly ChartType[] Types = [ChartType.Single, ChartType.Double, ChartType.CoOp, ChartType.HalfDouble, ChartType.SinglePerformance, ChartType.DoublePerformance];

    public static int PlaceOf(ChartType type) => Array.IndexOf(Types, type);

    public static string NoArtist(IStringLocalizer l) => l["Artist unknown"];

    public static string WhatBecameOfIt(SongItem item, MixEnum debut, IStringLocalizer l)
    {
        var name = item.Mix.GetShortName();
        if (item.Mixes.Contains(item.Mix)) return debut == item.Mix ? l["new on {0}", name] : l["Sessions: on {0}", name];
        var main = item.Mixes.Where(mix => !mix.IsBesideTheMainLine()).ToArray();
        return item.Mixes.Count == 1 || main.Length == 0
            ? l["only on {0} (small)", TrailWords.Mixes(item.Mixes.OrderBy(mix => mix.DisplayOrder()), l)]
            : l["Charts: until {0}", main.MaxBy(mix => mix.DisplayOrder()).GetShortName()];
    }
}

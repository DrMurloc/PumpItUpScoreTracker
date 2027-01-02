using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Components.Songs;

public sealed record ChartFolder(string Name, Folder? Bar, IReadOnlyList<ChangedChart> Charts);

public static class ChartFolders
{
    public const int ShownAtOnce = 36;

    public static IReadOnlyList<ChartFolder> Of(IReadOnlyList<ChangedChart> charts, IStringLocalizer L)
    {
        if (charts.Count <= ShownAtOnce) return [];
        var folders = charts.GroupBy(chart => (Side: chart.Chart.Type.Category(), Name: NameOf(chart.Chart, L))).OrderBy(folder => folder.Key.Side).ThenBy(folder => (int)folder.First().Chart.Level).ThenBy(folder => folder.Key.Name)
            .Select(folder => new ChartFolder(folder.Key.Name, BarOf(folder.First().Chart), folder.ToArray())).ToArray();
        return folders.Length > 1 ? folders : [];
    }

    public static IEnumerable<Chart> InTheirOrder(WhatChanged changed, IStringLocalizer L)
    {
        var folders = Of(changed.Charts, L);
        return changed.Songs.SelectMany(song => song.Charts).Concat((folders.Count > 0 ? folders.SelectMany(folder => folder.Charts) : changed.Charts).Select(chart => chart.Chart));
    }

    private static string NameOf(Chart chart, IStringLocalizer L)
    {
        return chart.Type == ChartType.CoOp ? L["Recap: Co-op"] : BarOf(chart)?.ToString() ?? OldLevel.InWords(chart, L);
    }

    private static Folder? BarOf(Chart chart)
    {
        return chart.Type == ChartType.CoOp || chart.Mix.HasTheOldScale() ? null : new Folder(chart.Type.Category().HeadType(), chart.Level);
    }
}

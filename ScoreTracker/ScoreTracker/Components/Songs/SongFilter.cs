using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Components;
using ScoreTracker.Web.Components.ChartList;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.Songs;

public static class SongFilter
{
    public static IReadOnlyList<ChartTrail> Trails(SongPage page)
    {
        return page.Charts.Select(chart => new ChartTrail(chart.Chart, ListedCharts.TrailOf(chart.Life))).ToArray();
    }

    public static string? InTheChartList(SongPage page)
    {
        if (page.Twins.Any(twin => twin.Song.Artist == page.Song.Artist)) return null;
        var filter = $"song = {Quoted(page.Song.Name)}";
        if (page.Twins.Count > 0) filter += $" and artist = {Quoted(page.Song.Artist)}";
        return (ChartListAddress.Empty with { Mixes = ChartListMixes.All, Filter = filter }).Written;
    }

    private static string Quoted(string name)
    {
        return $"'{name.Replace("'", "''")}'";
    }
}

using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Components.ChartList;

public static class ListedSongs
{
    public static IReadOnlyList<SongItem> In(ShownList list)
    {
        return list.Songs.Songs.Select(song => new SongItem(song.Song, list.Mix, song.Mixes)
        {
            Href = song.Song.PagePath(), Since = list.Songs.Known.Years.GetValueOrDefault(song.Mixes[0]), Lit = song.Lit,
            Charts = song.Charts.Select(chart => new ChartItem(chart, chart.Mix) { Yours = list.StatesOf(chart.Id) }).ToArray(),
            Others = song.Others.Select(chart => new ChartItem(chart, chart.Mix)).ToArray()
        }).ToArray();
    }
}

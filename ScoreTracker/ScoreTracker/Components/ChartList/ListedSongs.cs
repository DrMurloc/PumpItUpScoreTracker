using Microsoft.AspNetCore.Components;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components.Songs;

namespace ScoreTracker.Web.Components.ChartList;

public static class ListedSongs
{
    public static IReadOnlyList<SongItem> In(ShownList list)
    {
        return In(list.Songs.Songs, list.Mix, list.Songs.Known, list.Theirs);
    }

    public static IReadOnlyList<SongItem> In(IReadOnlyList<SongInAList> songs, MixEnum mix, KnownMixes known, PlayersCharts? theirs)
    {
        return songs.Select(song => new SongItem(song.Song, mix, song.Mixes)
        {
            Href = song.Song.PagePath(), Since = known.Years.GetValueOrDefault(song.Mixes[0]), Lit = song.Lit,
            Charts = song.Charts.Select(chart => new ChartItem(chart, chart.Mix) { Yours = theirs?.StatesOf(chart.Id) ?? [] }).ToArray(),
            Others = song.Others.Select(chart => new ChartItem(chart, chart.Mix)).ToArray()
        }).ToArray();
    }

    public static RenderFragment<SongItem> ByWhom(IReadOnlyList<SongInAList> songs)
    {
        var credits = songs.ToLookup(song => song.Song.PagePath(), song => song.Credit);
        return item => builder =>
        {
            builder.OpenComponent<Credit>(0);
            builder.AddComponentParameter(1, nameof(Credit.Pieces), credits[item.Href].First());
            builder.CloseComponent();
        };
    }
}

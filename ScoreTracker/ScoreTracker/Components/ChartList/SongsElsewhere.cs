using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.ChartList;

public sealed record SongsElsewhere(int Count, ChartListAddress Address, IReadOnlyList<SongElsewhere> Songs)
{
    private const int MostSongs = 8;
    private const int ChartsOfAFewSongs = 240;

    public static async Task<SongsElsewhere?> ReadAsync(IMediator mediator, ShownList list)
    {
        if (list.Page.Count > 0 || !list.Page.IsWhole || ChartListMixes.AreAll(list.Asked.Mixes)) return null;
        var question = new ChartListQuestion(list.Asked).Over(ChartListMixes.All, list.Mix);
        var asked = question.Address;
        if (list.Of != Listed.Charts)
        {
            var songs = await mediator.Send(new GetSongListQuery(ChartListMixes.All, list.Reader, list.Mix)
            {
                Text = asked.Text, Filter = asked.Filter, FilterIsFrom = question.FilterIsFrom, PageSize = MostSongs, FoundAs = list.Of
            });
            return songs.Count == 0 ? null : new SongsElsewhere(list.Of == Listed.Songs ? songs.Count : songs.EachList[list.Of], question.FilterIsFrom == null ? asked : asked with { Filter = songs.Filter, FilterIsFrom = null },
                list.IsOfSeveral || songs.Count > MostSongs ? [] : songs.Songs.Select(SongElsewhere.Of).ToArray());
        }

        var page = await mediator.Send(new GetChartListQuery(ChartListMixes.All, list.Reader)
        {
            Text = asked.Text, Filter = asked.Filter, FilterIsFrom = question.FilterIsFrom, Sort = ChartSearchSort.Name, PageSize = ChartsOfAFewSongs
        });
        return page.Count == 0 ? null : new SongsElsewhere(page.Count, question.FilterIsFrom == null ? asked : asked with { Filter = page.Filter, FilterIsFrom = null },
            list.IsOfSeveral || page.Count > page.Charts.Count ? [] : SongsOf(page));
    }

    private static IReadOnlyList<SongElsewhere> SongsOf(ChartListPage page)
    {
        var songs = page.Charts.GroupBy(result => result.Chart.Song).Select(song => SongElsewhere.Of(song.ToArray())).ToArray();
        return songs.Length > MostSongs ? [] : songs;
    }
}

public sealed record SongElsewhere(Song Song, MixEnum First, MixEnum Last, IReadOnlyList<(Chart Lowest, Chart Highest)> Levels)
{
    private static readonly ChartType[] Sides = [ChartType.Single, ChartType.Double, ChartType.HalfDouble, ChartType.CoOp];

    public static SongElsewhere Of(IReadOnlyList<ChartSearchResult> charts)
    {
        return Of(charts[0].Chart.Song, charts.SelectMany(result => result.Life).Select(on => on.Mix).Distinct().ToArray(), charts.Select(result => result.Chart));
    }

    public static SongElsewhere Of(SongInAList song)
    {
        return Of(song.Song, song.Mixes, song.Charts.Concat(song.Others));
    }

    private static SongElsewhere Of(Song song, IReadOnlyCollection<MixEnum> mixes, IEnumerable<Chart> charts)
    {
        var last = ChartListMixes.NewestOf(mixes);
        var there = charts.Where(chart => chart.Mix == last).ToLookup(chart => chart.Type);
        return new SongElsewhere(song, mixes.MinBy(mix => mix.DisplayOrder()), last, Sides.Where(there.Contains)
            .Select(side => (there[side].MinBy(chart => (int)chart.Level)!, there[side].MaxBy(chart => (int)chart.Level)!)).ToArray());
    }
}

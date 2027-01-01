using System.Globalization;
using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.Catalog.Domain.Songs;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetSongListHandler(ListFinder finder, SongReader reader, ChartNameReader names)
    : IRequestHandler<GetSongListQuery, SongListPage>
{
    public async Task<SongListPage> Handle(GetSongListQuery request, CancellationToken cancellationToken)
    {
        var found = await finder.Find(request, Listed.Songs, cancellationToken);
        var (catalog, index) = await reader.Read(cancellationToken);
        var songs = found.Charts.Select(chart => found.Mixes.Charts[chart].Chart).GroupBy(chart => catalog.Find(chart.Id)!.SongId)
            .Select(song => new FoundSong(song.Key, song.ToArray())).ToArray();

        var number = FoundForAList.PageOf(request, songs.Length);
        var shown = await Sort(songs, index, request, cancellationToken);
        if (!found.IsAFile) shown = shown.Skip((number - 1) * request.PageSize).Take(request.PageSize);
        var onACard = new SongsOnCards(catalog, index, found.Mixes, request);
        return found.SaidOn(new SongListPage(shown.Select(onACard.Of).ToArray(), songs.Length, number, index.Known));
    }

    private async Task<IEnumerable<FoundSong>> Sort(IEnumerable<FoundSong> songs, SongIndex index, GetSongListQuery asked, CancellationToken cancellationToken)
    {
        var places = await names.GetPlaces(CultureInfo.CurrentCulture, cancellationToken);
        Func<FoundSong, decimal?> key = asked.Sort switch
        {
            SongListSort.FirstMix => song => index.CameOutOn(song.Id)?.DayNumber,
            SongListSort.MixesItWasOn => song => index.MixesOf(song.Id).Count,
            SongListSort.ChartsFound => song => song.Charts.Count,
            SongListSort.Bpm => song => song.Song.Bpm?.Max,
            SongListSort.Length => song => song.Song.Duration > TimeSpan.Zero ? song.Song.Duration.Ticks : null,
            _ => song => places[song.Song.Name]
        };
        var turn = asked.IsTurnedRound == (asked.Sort == SongListSort.Name) ? -1 : 1;
        return songs.Select(song => (Song: song, Key: key(song) * turn)).OrderBy(each => each.Key == null).ThenBy(each => each.Key)
            .ThenBy(each => places[each.Song.Song.Name]).ThenBy(each => each.Song.Song.PagePath(), StringComparer.Ordinal).Select(each => each.Song);
    }
}

internal sealed record FoundSong(Guid Id, IReadOnlyList<Chart> Charts)
{
    public Song Song => Charts[0].Song;
}

internal sealed class SongsOnCards(ChartCatalog catalog, SongIndex index, PqlMixes mixes, GetSongListQuery asked)
{
    public SongInAList Of(FoundSong found)
    {
        var all = index.ChartsOf(found.Id);
        var there = all.Where(chart => mixes.Each.Any(mix => chart.In(mix) != null)).ToArray();
        var isAsked = !string.IsNullOrWhiteSpace(asked.Filter) || (!string.IsNullOrWhiteSpace(asked.Text) && found.Charts.Count < there.Length);
        var inView = isAsked || !mixes.AreSeveral ? [] : found.Charts.Where(chart => catalog.Find(chart.Id)!.In(asked.InView) != null).ToArray();
        var charts = inView.Length > 0 ? inView : found.Charts;
        var shown = charts.Select(chart => chart.Id).ToHashSet();
        return new SongInAList(found.Song, index.MixesOf(found.Id), charts,
            (mixes.AreSeveral ? all : there).Where(chart => !shown.Contains(chart.Id)).Select(ReadHere).ToArray())
        {
            Lit = isAsked ? all.Where(chart => shown.Contains(chart.Id)).SelectMany(chart => chart.On).Select(chart => chart.Mix).ToHashSet() : null
        };
    }

    private Chart ReadHere(ChartLineage chart)
    {
        return mixes.Each.Select(chart.In).OfType<Chart>().FirstOrDefault() ?? chart.On.InReadingOrder(on => on.Mix).First();
    }
}

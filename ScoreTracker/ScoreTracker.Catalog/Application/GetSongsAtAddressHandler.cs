using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Songs;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetSongsAtAddressHandler(SongReader songs, ChartFactReader facts)
    : IRequestHandler<GetSongsAtAddressQuery, SongsAtAnAddress>
{
    public async Task<SongsAtAnAddress> Handle(GetSongsAtAddressQuery request, CancellationToken cancellationToken)
    {
        var (catalog, index) = await songs.Read(cancellationToken);
        var at = SongsAt(request.Address);
        if (at is not [var song])
            return new SongsAtAnAddress(index.Known, null, at.Select(each => index.InShort(each, request.Mix))
                .OrderByDescending(each => each.Mixes[^1].DisplayOrder()).ToArray());

        var page = index.PageOf(song, request.Mix, SongsAt(ChartSlugs.SlugifySong(song.Song.Name)));
        var bests = request.UserId is { } userId
            ? new PlayerBests(await facts.GetBests(page.Mixes, userId, cancellationToken))
            : PlayerBests.OfNobody;
        return new SongsAtAnAddress(index.Known, page with
        {
            Charts = song.Charts.Select(chart => new ChartOfASong(ShownOn(chart), chart.On.Select(bests.OnAMix).ToArray()))
                .InTheSongsOrder(chart => chart.Chart).ToArray()
        }, []);

        Chart ShownOn(ChartLineage chart)
        {
            return song.Charts.Count == 1 ? chart.In(request.Mix) ?? chart.On[^1] : chart.ReadOn(request.Mix);
        }

        SongLineage[] SongsAt(string address)
        {
            return catalog.SongsAt(address).Select(each => each.WithoutGhosts()).OfType<SongLineage>().ToArray();
        }
    }
}

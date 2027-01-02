using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Songs;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetElsewhereHandler(SongReader reader) : IRequestHandler<GetElsewhereQuery, Elsewhere>
{
    private const int Pictured = 3;

    public async Task<Elsewhere> Handle(GetElsewhereQuery request, CancellationToken cancellationToken)
    {
        var (catalog, index) = await reader.Read(cancellationToken);
        return From(catalog, index, request.Mix);
    }

    internal static Elsewhere From(ChartCatalog catalog, SongIndex index, MixEnum mix)
    {
        var songs = catalog.Songs.Where(song => song.WithoutGhosts() != null).OrderBy(song => song.Song.Name).ThenBy(song => song.Id)
            .ToLookup(song => song.Charts.Any(chart => chart.In(mix) != null), ToFind);
        return new Elsewhere(songs[false].ToArray(), People(index.SongArtists), People(index.StepArtists)) { OnTheMix = songs[true].ToArray() };

        SongToFind ToFind(SongLineage song)
        {
            return new SongToFind(song.Song, index.MixesOf(song.Id)[^1], song.Song.Artist != Artists.NoCredit ? song.Song.Artist
                    : index.ArtistsOf(song.Id) is { Count: > 0 } artists ? string.Join(", ", artists.Select(artist => artist.Name)) : null,
                catalog.SongsAt(ChartSlugs.SlugifySong(song.Song.Name)).Count > 1);
        }

        PersonToFind[] People(People people)
        {
            return people.All.Select(person => new PersonToFind(person.Name, person.LeadsTo, person.Made, person.Charts.Any(chart => chart.In(mix) != null),
                person.Songs.OrderBy(song => index.MixesOf(song.Id)[0].DisplayOrder()).Take(Pictured).Select(song => song.Song).ToArray())
            {
                KnownAs = person.KnownAs.Where(credit => credit != person.Name).ToArray(), AlsoIn = person.AlsoAs.Except(person.KnownAs).ToArray()
            }).ToArray();
        }
    }
}

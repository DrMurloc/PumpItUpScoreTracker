using System.Globalization;
using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Songs;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetSongArtistHandler(ArtistReader artists, SongReader songs, ChartNameReader names)
    : IRequestHandler<GetSongArtistQuery, ArtistAtAnAddress<SongArtistPage>>
{
    private const int MostSteppers = 4;
    private const int MostOthers = 6;

    public async Task<ArtistAtAnAddress<SongArtistPage>> Handle(GetSongArtistQuery request, CancellationToken cancellationToken)
    {
        var (index, person) = await artists.Find(request, Listed.SongArtists, cancellationToken);
        if (person is not { Page: { } address }) return new ArtistAtAnAddress<SongArtistPage>(null, person?.LeadsTo);

        var (catalog, _) = await songs.Read(cancellationToken);
        var places = await names.GetPlaces(CultureInfo.CurrentCulture, cancellationToken);
        var inOrder = person.Songs.OrderBy(song => index.MixesOf(song.Id)[0].DisplayOrder()).ThenBy(song => places[song.Song.Name]).ToArray();
        var looked = await artists.Look(request, inOrder, song => song.Charts, cancellationToken);
        var onACard = new SongsOnCards(catalog, index, looked.Mixes, request.InView, !string.IsNullOrWhiteSpace(request.Filter), isTyped: false);
        var shown = looked.Shown.Select(song => onACard.Of(new FoundSong(song.Id, song.Charts.Where(looked.Fits).Select(chart => chart.ReadOn(looked.Mixes)).ToArray()))).ToArray();
        var others = Counted(person.Songs.SelectMany(song => index.ArtistsOf(song.Id)).Where(other => other != person)).ToArray();
        var page = new SongArtistPage(person.Name, address, index.Known)
        {
            Ways = looked.Ways, Way = looked.Way, Shown = shown,
            WithOthers = person.Songs.Count(song => index.ArtistsOf(song.Id).Count > 1),
            SongsOnTheMix = person.Songs.Count(song => index.MixesOf(song.Id).Contains(request.InView)),
            LastOn = person.Songs.Select(song => index.MixesOf(song.Id)[^1]).MaxBy(mix => mix.DisplayOrder()),
            AlwaysWith = others.FirstOrDefault(other => other.Together == person.Made).Person?.Name,
            Others = others.Take(MostOthers).Select(InShort).ToArray(),
            Steppers = Counted(person.Charts.SelectMany(chart => index.SteppersOf(chart))).Take(MostSteppers).Select(InShort).ToArray(),
            Came = inOrder.GroupBy(song => index.MixesOf(song.Id)[0]).Select(mix => new SongsOfAMix(mix.Key,
                mix.Select(song => new SongOfAnArtist(song.Song, index.MixesOf(song.Id).Contains(request.InView))).ToArray())).ToArray()
        };
        return new ArtistAtAnAddress<SongArtistPage>(await artists.About(page, request, Listed.SongArtists, person,
            shown.SelectMany(song => song.Charts).ToArray(), cancellationToken));
    }

    private static IEnumerable<(Person Person, int Together)> Counted(IEnumerable<Person> people)
    {
        return people.GroupBy(person => person, ReferenceEqualityComparer.Instance).Select(person => (Person: (Person)person.Key!, Together: person.Count()))
            .OrderByDescending(each => each.Together).ThenBy(each => each.Person.Name);
    }

    private static PersonInShort InShort((Person Person, int Together) each)
    {
        return new PersonInShort(each.Person.Name, each.Person.Page, each.Together);
    }
}

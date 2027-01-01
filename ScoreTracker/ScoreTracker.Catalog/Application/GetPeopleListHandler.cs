using System.Globalization;
using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.Catalog.Domain.Search;
using ScoreTracker.Catalog.Domain.Songs;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetPeopleListHandler(ListFinder finder, SongReader reader) : IRequestHandler<GetPeopleListQuery, PeopleListPage>
{
    private const int Pictured = 3;

    public async Task<PeopleListPage> Handle(GetPeopleListQuery request, CancellationToken cancellationToken)
    {
        var found = await finder.Find(request, request.Of, cancellationToken);
        var (catalog, index) = await reader.Read(cancellationToken);
        var (mixes, all, isOfSongs) = (found.Mixes, found.Mixes.PeopleIn(request.Of), request.Of == Listed.SongArtists);
        var entries = mixes.EntriesOf(request.Of, found.Search.Found);
        var people = (found.Typed.People is { } typed ? entries.And(typed) : entries).Each.Select(person =>
        {
            var charts = all[person].Charts.And(found.Search.Found);
            return new FoundPerson(index.Of(request.Of).Called(all[person].Name)!, charts, mixes.Count(isOfSongs ? Listed.Songs : Listed.Charts, charts));
        }).ToArray();

        var number = FoundForAList.PageOf(request, people.Length);
        var shown = Sort(people, index, request);
        if (!found.IsAFile) shown = shown.Skip((number - 1) * request.PageSize).Take(request.PageSize);
        return found.SaidOn(new PeopleListPage(shown.Select(InAList).ToArray(), people.Length, number, people.Select(person => person.Made).DefaultIfEmpty().Max()));

        PersonInAList InAList(FoundPerson those)
        {
            var (person, charts) = (those.Person, those.Charts.Each.Select(chart => mixes.Charts[chart].Chart).ToArray());
            var songs = charts.Select(chart => catalog.Find(chart.Id)!.SongId).Distinct().OrderBy(song => index.MixesOf(song)[0].DisplayOrder()).ToArray();
            var years = (isOfSongs ? songs.Select(song => index.MixesOf(song)[0]) : charts.Select(chart => catalog.Find(chart.Id)!.On[0].Mix)).Distinct()
                .Select(mix => index.Known.Years[mix]).ToArray();
            return new PersonInAList(person.Name, person.LeadsTo, those.Made)
            {
                As = found.Typed.Words.Count == 0 || new SearchedName(person.Name).Fits(found.Typed.Words) ? null
                    : person.KnownAs.FirstOrDefault(name => new SearchedName(name).Fits(found.Typed.Words)),
                OnlySong = person.Page == null ? person.Songs[0].Song : null,
                From = years.Min(), To = years.Max(),
                Songs = isOfSongs ? songs.Take(Pictured).Select(song => index.SongOf(song)).ToArray() : [],
                Levels = isOfSongs ? new Dictionary<(ChartType, int), int>() : ByLevel(charts)
            };
        }
    }

    public static IReadOnlyDictionary<(ChartType Type, int Level), int> ByLevel(IEnumerable<Chart> charts)
    {
        return charts.Where(chart => !chart.Mix.HasTheOldScale() && chart.Type != ChartType.CoOp).GroupBy(chart => (chart.Type, (int)chart.Level))
            .ToDictionary(folder => folder.Key, folder => folder.Count());
    }

    private static IEnumerable<FoundPerson> Sort(IReadOnlyList<FoundPerson> people, SongIndex index, GetPeopleListQuery asked)
    {
        var places = people.OrderBy(each => each.Person.Name.ToString(), ChartNameReader.ByLetters(CultureInfo.CurrentCulture)).ThenBy(each => each.Person.Path, StringComparer.Ordinal)
            .Select((each, place) => (each.Person, place)).ToDictionary(each => each.Person, each => each.place, ReferenceEqualityComparer.Instance);
        var turn = asked.IsTurnedRound == (asked.Sort == PeopleListSort.Name) ? -1 : 1;
        return people.Select(each => (Person: each, Key: KeyOf(each) * turn, Place: places[each.Person]))
            .OrderBy(each => each.Key == null).ThenBy(each => each.Key).ThenBy(each => each.Place).Select(each => each.Person);

        int? KeyOf(FoundPerson person)
        {
            return asked.Sort switch
            {
                PeopleListSort.Name => places[person.Person],
                PeopleListSort.First => FirstDayOf(person.Person),
                _ => person.Made
            };
        }

        int? FirstDayOf(Person person)
        {
            return (asked.Of == Listed.SongArtists ? person.Songs.Select(song => index.CameOutOn(song.Id)) : person.Charts.Select(index.CameOutOn)).Min()?.DayNumber;
        }
    }

    private sealed record FoundPerson(Person Person, PqlChartSet Charts, int Made);
}

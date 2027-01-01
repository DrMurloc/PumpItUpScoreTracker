using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Domain.Songs;

internal sealed record Person(Name Name, string Path, int Made, IReadOnlyList<SongLineage> Songs, IReadOnlyList<ChartLineage> Charts)
{
    public IReadOnlyList<string> AlsoAs { get; init; } = [];

    public IReadOnlyList<string> KnownAs { get; init; } = [];

    public string? Page => Made > 1 ? Path : null;

    public string LeadsTo => Page ?? Songs[0].Song.PagePath();
}

internal sealed class People
{
    private readonly Dictionary<string, Person> _byAddress;
    private readonly Dictionary<Name, IReadOnlyList<Person>> _byCredit;
    private readonly Dictionary<Name, Person> _byName;

    private People(string root, IReadOnlyCollection<Work> works)
    {
        var credited = works.SelectMany(work => work.By.Select(person => (Person: person, Work: work))).GroupBy(each => each.Person, each => (Written: each.Person.ToString(), each.Work))
            .Select(person => (Works: person.Select(each => each.Work).ToArray(),
                Name: Name.From(person.GroupBy(each => each.Written).MaxBy(written => written.Count())!.Key)))
            .OrderByDescending(person => person.Works.Length).ThenBy(person => person.Name);
        _byAddress = new Dictionary<string, Person>(StringComparer.Ordinal);
        foreach (var (made, name) in credited)
        {
            var address = Free(ChartSlugs.SlugifySong(name));
            _byAddress[address] = new Person(name, $"{root}/{address}", made.Length, made.Select(work => work.Song).DistinctBy(song => song.Id).ToArray(), made.SelectMany(work => work.Charts).ToArray())
            {
                AlsoAs = MostFirst(made.Where(work => !work.Credit.Contains(name))),
                KnownAs = [name, ..MostFirst(made.Where(work => work.By.Count == 1))]
            };
        }

        _byName = _byAddress.Values.ToDictionary(person => person.Name);
        _byCredit = works.DistinctBy(work => work.Credit).ToDictionary(work => work.Credit, work => (IReadOnlyList<Person>)work.By.Select(person => _byName[person]).ToArray());
    }

    public IReadOnlyCollection<Person> All => _byAddress.Values;

    public static People WhoMadeTheSongs(string root, IEnumerable<SongLineage> songs)
    {
        return new People(root, songs.Select(song => new Work(song.Song.Artist, Artists.WhoMade(song.Song), song, song.Charts)).ToArray());
    }

    public static People WhoMadeTheSteps(string root, IEnumerable<SongLineage> songs)
    {
        return new People(root, songs.SelectMany(song => song.Charts.Select(chart => (Song: song, Chart: chart)))
            .GroupBy(each => each.Chart.On[0].StepArtist ?? Artists.NoCredit).SelectMany(credit =>
            {
                var by = Artists.WhoStepped(credit.First().Chart.On[0]);
                return credit.Select(each => new Work(credit.Key, by, each.Song, [each.Chart]));
            }).ToArray());
    }

    public Person? At(string address)
    {
        return _byAddress.GetValueOrDefault(address.ToLowerInvariant());
    }

    public Person? Called(Name name)
    {
        return _byName.GetValueOrDefault(name);
    }

    public IReadOnlyList<Person> Behind(Name? credit)
    {
        return credit is { } printed ? _byCredit.GetValueOrDefault(printed, []) : [];
    }

    public int HowManyMadeMoreThan(Person person)
    {
        return _byAddress.Values.Count(other => other.Made > person.Made);
    }

    public IReadOnlyList<CreditPiece> Linked(IEnumerable<(string Words, Name? Person)> credit)
    {
        return credit.Select(piece => piece.Person is { } name && Called(name) is { } person ? new CreditPiece(piece.Words, person.Name, person.Page) : new CreditPiece(piece.Words)).ToArray();
    }

    private static string[] MostFirst(IEnumerable<Work> works)
    {
        return works.Where(work => work.Credit != Artists.NoCredit).GroupBy(work => work.Credit.ToString()).OrderByDescending(credit => credit.Count()).Select(credit => credit.Key).ToArray();
    }

    private string Free(string address)
    {
        var free = address;
        for (var another = 2; _byAddress.ContainsKey(free); another++) free = $"{address}-{another}";
        return free;
    }

    private sealed record Work(Name Credit, IReadOnlyList<Name> By, SongLineage Song, IReadOnlyList<ChartLineage> Charts);
}

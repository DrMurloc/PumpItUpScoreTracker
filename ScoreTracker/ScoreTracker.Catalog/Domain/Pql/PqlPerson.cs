using ScoreTracker.Catalog.Domain.Search;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed record PqlPerson(string Name, PqlChartSet Charts, IReadOnlyList<SearchedName> KnownAs)
{
    public static IReadOnlyList<PqlPerson> WhoMadeTheSongs(IReadOnlyList<PqlChart> charts)
    {
        var made = new Dictionary<(Name Song, Name Credit), IReadOnlyList<Name>>();
        return Behind(charts, facts =>
        {
            var song = facts.Chart.Song;
            if (!made.TryGetValue((song.Name, song.Artist), out var people))
                made[(song.Name, song.Artist)] = people = Artists.WhoMade(song);
            return (song.Artist, people);
        });
    }

    public static IReadOnlyList<PqlPerson> WhoMadeTheSteps(IReadOnlyList<PqlChart> charts)
    {
        var made = new Dictionary<Name, IReadOnlyList<Name>>();
        return Behind(charts, facts =>
        {
            if (facts.Chart.StepArtist is not { } credit) return (Artists.NoCredit, []);
            if (!made.TryGetValue(credit, out var people)) made[credit] = people = Artists.WhoStepped(facts.Chart);
            return (credit, people);
        });
    }

    private static IReadOnlyList<PqlPerson> Behind(IReadOnlyList<PqlChart> charts,
        Func<PqlChart, (Name Credit, IReadOnlyList<Name> People)> who)
    {
        var all = new Dictionary<Name, (List<int> Charts, HashSet<Name> KnownAs)>();
        for (var chart = 0; chart < charts.Count; chart++)
        {
            var (credit, people) = who(charts[chart]);
            foreach (var person in people)
            {
                if (!all.TryGetValue(person, out var known)) all[person] = known = ([], [person]);
                known.Charts.Add(chart);
                if (people.Count == 1 && credit != Artists.NoCredit) known.KnownAs.Add(credit);
            }
        }

        return all.Select(person => new PqlPerson(person.Key, PqlChartSet.Of(charts.Count, [person.Value.Charts.ToArray()]),
            person.Value.KnownAs.Select(name => new SearchedName(name)).ToArray())).ToArray();
    }
}

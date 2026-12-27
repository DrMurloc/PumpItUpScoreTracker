namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class PeopleTheyKnow
{
    public PeopleTheyKnow(PlayersYear year, Others others)
    {
        Communities = others.InTheirCommunities().ToArray();
        Known = new SortedSet<Guid>(Communities.SelectMany(community => community.Others).Select(member => member.Person));
        SongsWith = year.Crowd.Together.SongsWithEachOther(year.Person, year.Phoenix2.DatedPlays)
            .ToDictionary(person => person.Key, person => person.Count());
    }

    public IReadOnlyList<(Guid Id, IReadOnlyList<YearForOthers> Others)> Communities { get; }

    public IReadOnlySet<Guid> Known { get; }

    public IReadOnlyDictionary<Guid, int> SongsWith { get; }
}

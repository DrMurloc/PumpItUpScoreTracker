namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class PeopleTheyKnow
{
    private readonly IReadOnlyDictionary<Guid, int> _communitiesWith;
    private readonly ILookup<Guid, RecapPlay> _songsWith;

    public PeopleTheyKnow(PlayersYear year, Others others)
    {
        _songsWith = year.Crowd.Together.SongsWithEachOther(year.Person, year.Phoenix2.DatedPlays);
        Communities = others.EverybodyInTheCommunitiesOf(year).ToArray();
        _communitiesWith = Communities.SelectMany(community => community.Others).CountBy(member => member.Id)
            .ToDictionary(member => member.Key, member => member.Value);
        ClosestFirst = InOrder(_communitiesWith.Keys);
    }

    public IReadOnlyList<(Guid Id, IReadOnlyList<Member> Others)> Communities { get; }

    public IReadOnlyList<Guid> ClosestFirst { get; }

    public bool Know(Guid person)
    {
        return _communitiesWith.ContainsKey(person);
    }

    public int SongsWith(Guid person)
    {
        return _songsWith[person].Count();
    }

    public IReadOnlyList<Guid> InOrder(IEnumerable<Guid> people)
    {
        return people.OrderByDescending(Know).ThenByDescending(SongsWith)
            .ThenByDescending(person => _communitiesWith.GetValueOrDefault(person)).ThenBy(person => person).ToArray();
    }
}

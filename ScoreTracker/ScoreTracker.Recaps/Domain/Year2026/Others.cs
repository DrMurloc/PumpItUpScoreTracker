using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class Others
{
    private readonly IReadOnlyList<(Guid Person, IReadOnlySet<Badge2026> Badges)> _badges;
    private readonly ILookup<Guid, IReadOnlyList<Member>> _communities;
    private readonly ILookup<Name, Member> _flags;
    private readonly ILookup<Name, Guid> _titles;
    private readonly IReadOnlySet<Guid> _titled;

    public Others(Everybody everybody, Crowd crowd,
        IReadOnlyDictionary<Guid, IReadOnlyDictionary<Badge2026, MeasuredBadge>> badges, DateTimeOffset now)
    {
        Crowd = crowd;
        Today = DateOnly.FromDateTime(now.UtcDateTime);
        var players = everybody.Players.Where(player => !player.IsSecondAccount && badges.ContainsKey(player.Id)).ToArray();
        var onPhoenix2 = players.Where(player => player.Scores.Mixes.ContainsKey(MixEnum.Phoenix2)).ToArray();
        var people = onPhoenix2.Select(player => (Person: player.Id, Player: player.Scores.Mixes[MixEnum.Phoenix2]))
            .ToArray();

        FirstTries = new FirstTries(people);
        Walls = new Walls(people);
        FinishedRuns = new SimilarRuns(people.SelectMany(person =>
            JudgedRuns.FinishedOf(person.Player).Select(run => (person.Person, run))));

        _badges = onPhoenix2.Select(player => (player.Id, (IReadOnlySet<Badge2026>)badges[player.Id]
            .Where(badge => badge.Value.IsEarned).Select(badge => badge.Key).ToHashSet())).ToArray();
        _titles = onPhoenix2.SelectMany(player => player.Titles.Select(title => (Title: title, player.Id)))
            .ToLookup(held => held.Title, held => held.Id);
        _titled = onPhoenix2.Where(player => player.Titles.Count > 0).Select(player => player.Id).ToHashSet();

        var members = players.ToDictionary(player => player.Id, player => new Member(player));
        _flags = players.Where(player => player.Country != null)
            .ToLookup(player => player.Country!.Value, player => members[player.Id]);
        _communities = everybody.Communities
            .Select(community => (community.Members, OnPhoenix2: (IReadOnlyList<Member>)community.Members
                .Where(members.ContainsKey).Select(member => members[member]).Where(member => member.PlaysPhoenix2)
                .ToArray()))
            .SelectMany(community => community.Members.Select(member => (Member: member, community.OnPhoenix2)))
            .ToLookup(community => community.Member, community => community.OnPhoenix2);
    }

    public Crowd Crowd { get; }

    public DateOnly Today { get; }

    public FirstTries FirstTries { get; }

    public Walls Walls { get; }

    public SimilarRuns FinishedRuns { get; }

    public IReadOnlyList<Member> UnderTheFlagOf(PlayersYear year)
    {
        return year.Player.Country is { } country
            ? _flags[country].Where(member => member.Id != year.Person).ToArray()
            : Array.Empty<Member>();
    }

    public IEnumerable<IReadOnlyList<Member>> CommunitiesOf(PlayersYear year)
    {
        return _communities[year.Player.Id]
            .Select(community => community.Where(member => member.Id != year.Person).ToArray());
    }

    public int Holding(Name title, Guid leavingOut)
    {
        return _titles[title].Count(person => person != leavingOut);
    }

    public int WithATitle(Guid leavingOut)
    {
        return _titled.Count - (_titled.Contains(leavingOut) ? 1 : 0);
    }

    public bool HoldBoth(Badge2026 one, Badge2026 other, Guid leavingOut)
    {
        return _badges.Any(person => person.Person != leavingOut && person.Badges.Contains(one)
                                     && person.Badges.Contains(other));
    }
}

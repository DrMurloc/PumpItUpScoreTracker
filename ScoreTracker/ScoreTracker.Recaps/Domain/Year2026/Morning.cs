using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class Morning
{
    private readonly IReadOnlyDictionary<Achievement2026, int> _achievementHolders;
    private readonly IReadOnlyDictionary<Badge2026, int> _badgeHolders;
    private readonly IReadOnlyDictionary<Guid, WhoTheyAre> _everybody;
    private readonly IReadOnlySet<Guid> _onRise;
    private readonly int _playersOnPhoenix2;
    private readonly IReadOnlyList<int> _rungs;

    public Morning(Everybody everybody, Compared compared,
        IReadOnlyCollection<(PlayersNumbers Person, IReadOnlyDictionary<Achievement2026, Deed> Achievements, WhoTheyAre Who)> counted)
    {
        Edition = everybody.Edition;
        Charts = everybody.Charts;
        BestPasses = everybody.BestPasses;
        Compared = compared;
        FirstPlaces = new FirstPlaces(counted.Select(person => person.Person));
        _everybody = counted.ToDictionary(person => person.Person.Year.Year.Player.Id, person => person.Who);
        _onRise = counted.Where(person => person.Person.Year.ChartsOnRise > 0).Select(person => person.Person.Year.Year.Player.Id)
            .ToHashSet();
        _rungs = counted.Where(person => person.Person.AsAMember!.Member.PlaysPhoenix2)
            .Select(person => TheirCoOps.RungOf(person.Person.Year.Year.Player)).OfType<int>().ToArray();
        _badgeHolders = Badges.All.Keys.ToDictionary(badge => badge, badge => counted.Count(person => person.Person.Year.Year.Holds(badge)));
        _achievementHolders = Achievements.HoldersAmong(counted.Select(person => person.Achievements).ToArray());
        _playersOnPhoenix2 = compared.Others.Members.Values.Count(member => member.PlaysPhoenix2 && _everybody.ContainsKey(member.Id));
    }

    public RecapEdition Edition { get; }

    public IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>> Charts { get; }

    public IReadOnlyDictionary<MixEnum, BestPasses> BestPasses { get; }

    public Compared Compared { get; }

    public FirstPlaces FirstPlaces { get; }

    public int HoldersOf(Achievement2026 achievement)
    {
        return _achievementHolders[achievement];
    }

    public Holders HoldersWithTheSecondAccount(TheirYear year, IEnumerable<Badge2026> badges, IEnumerable<Achievement2026> achievements)
    {
        return new Holders(_playersOnPhoenix2 + 1, _onRise.Count + (year.ChartsOnRise > 0 ? 1 : 0), WithOneMore(_badgeHolders, badges),
            WithOneMore(_achievementHolders, achievements));
    }

    public PlayerType2026? TypeOf(Guid person)
    {
        return _everybody.GetValueOrDefault(person)?.Type?.Type;
    }

    public KindOfYear2026? YearOf(Guid person)
    {
        return _everybody.GetValueOrDefault(person)?.What.Kind;
    }

    public bool IsOnRise(Guid person)
    {
        return _onRise.Contains(person);
    }

    public Somebody SomebodyCalled(Guid person)
    {
        return new Somebody(person, TypeOf(person));
    }

    public IReadOnlyDictionary<PlayerType2026, int> PlayersOfEachType(PlayersYear year, PlayerType2026 own)
    {
        return CountOf(_everybody.Where(person => person.Key != year.Person).Select(person => person.Value.Type?.Type).Append(own));
    }

    public IReadOnlyDictionary<KindOfYear2026, int> PlayersOfEachKind(PlayersYear year, KindOfYear2026 own)
    {
        return CountOf(_everybody.Where(person => person.Key != year.Person)
            .Select(person => (KindOfYear2026?)person.Value.What.Kind).Append(own));
    }

    public RecapShared InEveryDeck()
    {
        return new RecapShared(_everybody.Count)
        {
            PlayersOnPhoenix2 = _playersOnPhoenix2,
            PlayersOnRise = _onRise.Count,
            PlayersOfEachType = CountOf(_everybody.Values.Select(person => person.Type?.Type)),
            PlayersOfEachKind = CountOf(_everybody.Values.Select(person => (KindOfYear2026?)person.What.Kind)),
            BadgeHolders = _badgeHolders,
            AchievementHolders = _achievementHolders,
            CoOpsByPlayers = TheirCoOps.ByPlayers(Compared.Others.Crowd.Charts.ThereByTheEndOfIt.Where(TheirCoOps.IsACoOp)),
            CoOpTitleHolders = CoOpLadder.Rungs.Select((_, i) => _rungs.Count(rung => rung > i)).ToArray(),
            Flags = Compared.Groups.Flags,
            Communities = Compared.Groups.Communities
        };
    }

    private static IReadOnlyDictionary<T, int> WithOneMore<T>(IReadOnlyDictionary<T, int> holders, IEnumerable<T> held) where T : notnull
    {
        var more = held.ToHashSet();
        return holders.ToDictionary(thing => thing.Key, thing => thing.Value + (more.Contains(thing.Key) ? 1 : 0));
    }

    private static IReadOnlyDictionary<T, int> CountOf<T>(IEnumerable<T?> people) where T : struct
    {
        return people.OfType<T>().CountBy(one => one).OrderByDescending(one => one.Value)
            .ToDictionary(one => one.Key, one => one.Value);
    }
}

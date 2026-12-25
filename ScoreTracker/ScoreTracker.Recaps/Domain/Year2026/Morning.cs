using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class Morning
{
    private readonly IReadOnlyDictionary<Achievement2026, int> _achievementHolders;
    private readonly IReadOnlyDictionary<Badge2026, int> _badgeHolders;
    private readonly IReadOnlyDictionary<Guid, (PlayerType2026? Type, KindOfYear2026 Year)> _everybody;
    private readonly Everybody _exceptThePlayers;
    private readonly IReadOnlySet<Guid> _onRise;
    private readonly IReadOnlyList<int> _rungs;

    public Morning(Everybody everybody, Compared compared,
        IReadOnlyCollection<(PlayersNumbers Person, IReadOnlyDictionary<Achievement2026, Deed> Achievements, WhoTheyAre Who)> counted)
    {
        Edition = everybody.Edition;
        Charts = everybody.Charts;
        BestPasses = everybody.BestPasses;
        Compared = compared;
        _exceptThePlayers = everybody with { Players = Array.Empty<RecapPlayer>() };
        _everybody = counted.ToDictionary(person => person.Person.Year.Year.Player.Id,
            person => (person.Who.Type?.Type, person.Who.What.Kind));
        _onRise = counted.Where(person => person.Person.Year.ChartsOnRise > 0).Select(person => person.Person.Year.Year.Player.Id)
            .ToHashSet();
        _rungs = counted.Where(person => person.Person.AsAMember!.Member.PlaysPhoenix2)
            .Select(person => TheirCoOps.RungOf(person.Person.Year.Year.Player)).OfType<int>().ToArray();
        _badgeHolders = Badges.All.Keys.ToDictionary(badge => badge, badge => counted.Count(person => person.Person.Year.Year.Holds(badge)));
        _achievementHolders = Achievements.HoldersAmong(counted.Select(person => person.Achievements).ToArray());
    }

    public RecapEdition Edition { get; }

    public IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>> Charts { get; private set; }

    public IReadOnlyDictionary<MixEnum, BestPasses> BestPasses { get; }

    public Compared Compared { get; }

    public OnWorldBoards OnWorldBoards => _exceptThePlayers.OnWorldBoards;

    public void UseTheChartsThereAreNow(IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>> charts)
    {
        if (Charts is { } before && charts.All(mix => AreTheSame(mix.Value, before[mix.Key]))) return;

        Compared.Others.Crowd.Charts = new ChartsOfTheYear(_exceptThePlayers with { Charts = charts });
        Charts = charts;
    }

    public int HoldersOf(Achievement2026 achievement)
    {
        return _achievementHolders[achievement];
    }

    public PlayerType2026? TypeOf(Guid person)
    {
        return _everybody.GetValueOrDefault(person).Type;
    }

    public KindOfYear2026? YearOf(Guid person)
    {
        return _everybody.TryGetValue(person, out var who) ? who.Year : null;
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
        return CountOf(_everybody.Where(person => person.Key != year.Person).Select(person => person.Value.Type).Append(own));
    }

    public IReadOnlyDictionary<KindOfYear2026, int> PlayersOfEachKind(PlayersYear year, KindOfYear2026 own)
    {
        return CountOf(_everybody.Where(person => person.Key != year.Person)
            .Select(person => (KindOfYear2026?)person.Value.Year).Append(own));
    }

    public RecapShared InEveryDeck()
    {
        return new RecapShared(_everybody.Count)
        {
            PlayersOnPhoenix2 = Compared.Others.Members.Values.Count(member => member.PlaysPhoenix2 && _everybody.ContainsKey(member.Id)),
            PlayersOnRise = _onRise.Count,
            BadgeHolders = _badgeHolders,
            AchievementHolders = _achievementHolders,
            CoOpsByPlayers = TheirCoOps.ByPlayers(Compared.Others.Crowd.Charts.ThereByTheEndOfIt.Where(TheirCoOps.IsACoOp)),
            CoOpTitleHolders = CoOpLadder.Rungs.Select((_, i) => _rungs.Count(rung => rung > i)).ToArray(),
            Flags = Compared.Groups.Flags,
            Communities = Compared.Groups.Communities
        };
    }

    private static bool AreTheSame(IReadOnlyDictionary<Guid, Chart> charts, IReadOnlyDictionary<Guid, Chart> before)
    {
        return charts.Count == before.Count
               && charts.All(chart => ReferenceEquals(chart.Value, before.GetValueOrDefault(chart.Key)));
    }

    private static IReadOnlyDictionary<T, int> CountOf<T>(IEnumerable<T?> people) where T : struct
    {
        return people.OfType<T>().CountBy(one => one).OrderByDescending(one => one.Value)
            .ToDictionary(one => one.Key, one => one.Value);
    }
}

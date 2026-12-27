using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class Morning
{
    private readonly IReadOnlyDictionary<Guid, WhatTheyHold> _everybody;
    private readonly Everybody _exceptThePlayers;
    private readonly Holders _holders;
    private readonly IReadOnlyList<int> _rungs;
    private readonly UsualImport? _usualImport;

    public Morning(Everybody everybody, Compared compared,
        IReadOnlyCollection<(PlayersNumbers Person, IReadOnlyDictionary<Achievement2026, Deed> Achievements, WhoTheyAre Who)> counted)
    {
        Edition = everybody.Edition;
        Charts = everybody.Charts;
        BestPasses = everybody.BestPasses;
        Compared = compared;
        FirstPlaces = new FirstPlaces(counted.Select(person => person.Person));
        _exceptThePlayers = everybody with { Players = Array.Empty<RecapPlayer>() };
        _everybody = counted.ToDictionary(person => person.Person.Year.Year.Player.Id,
            person => WhatTheyHold.Of(person.Person.Year, person.Who, person.Achievements.Keys));
        _holders = WhatTheyHold.Count(_everybody.Values.ToArray());
        _rungs = counted.Where(person => person.Person.AsAMember!.Member.PlaysPhoenix2)
            .Select(person => TheirCoOps.RungOf(person.Person.Year.Year.Player)).OfType<int>().ToArray();
        _usualImport = UsualImportOf(counted.Select(person => person.Person.Year.Year)
            .Where(year => TheStart.HasImportedOnASingleDay(year.Player)).ToArray());
    }

    public RecapEdition Edition { get; }

    public IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>> Charts { get; private set; }

    public IReadOnlyDictionary<MixEnum, BestPasses> BestPasses { get; }

    public Compared Compared { get; }

    public FirstPlaces FirstPlaces { get; }

    public OnWorldBoards OnWorldBoards => _exceptThePlayers.OnWorldBoards;

    public void UseTheChartsThereAreNow(IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>> charts)
    {
        if (Charts is { } before && charts.All(mix => AreTheSame(mix.Value, before[mix.Key]))) return;

        Compared.Others.Crowd.Charts = new ChartsOfTheYear(_exceptThePlayers with { Charts = charts });
        Charts = charts;
    }

    public int HoldersOf(Achievement2026 achievement)
    {
        return _holders.OfAchievements[achievement];
    }

    public Holders? HoldersUnlessAsThatMorning(Guid person, WhatTheyHold now)
    {
        return now.CountsLike(_everybody.GetValueOrDefault(person))
            ? null
            : WhatTheyHold.Count(_everybody.Where(other => other.Key != person).Select(other => other.Value).Append(now).ToArray());
    }

    public PlayerType2026? TypeOf(Guid person)
    {
        return _everybody.GetValueOrDefault(person)?.Type;
    }

    public KindOfYear2026? YearOf(Guid person)
    {
        return _everybody.GetValueOrDefault(person)?.Year;
    }

    public bool IsOnRise(Guid person)
    {
        return _everybody.GetValueOrDefault(person) is { IsOnRise: true };
    }

    public Share PlayersWithFewerSteps(Guid person, int steps)
    {
        var others = _everybody.Where(other => other.Key != person).Select(other => other.Value.Steps).ToArray();
        return new Share(others.Count(theirs => theirs < steps), others.Length + 1);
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
            PlayersOnPhoenix2 = _holders.PlayersOnPhoenix2,
            PlayersOfEachType = CountOf(_everybody.Values.Select(person => person.Type)),
            PlayersOfEachKind = CountOf(_everybody.Values.Select(person => (KindOfYear2026?)person.Year)),
            PlayersOnRise = _holders.PlayersOnRise,
            BadgeHolders = _holders.OfBadges,
            AchievementHolders = _holders.OfAchievements,
            CoOpsByPlayers = TheirCoOps.ByPlayers(Compared.Others.Crowd.Charts.ThereByTheEndOfIt.Where(TheirCoOps.IsACoOp)),
            CoOpTitleHolders = CoOpLadder.Rungs.Select((_, i) => _rungs.Count(rung => rung > i)).ToArray(),
            UsualImport = _usualImport,
            Flags = Compared.Groups.Flags,
            Communities = Compared.Groups.Communities
        };
    }

    private static UsualImport? UsualImportOf(IReadOnlyCollection<PlayersYear> people)
    {
        return people.Count == 0
            ? null
            : new UsualImport(MiddleOf(year => year.Phoenix2.Plays.Count), MiddleOf(year => year.Phoenix2.PassedCharts.Count),
                MiddleOf(year => year.Player.Titles.Count));

        int MiddleOf(Func<PlayersYear, int> count)
        {
            return (int)Math.Round(Middle.Of(people.Select(year => (double)count(year))), MidpointRounding.AwayFromZero);
        }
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

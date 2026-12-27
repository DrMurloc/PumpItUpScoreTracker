using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed record Everybody
{
    private readonly Lazy<Groups> _groups;
    private readonly IReadOnlyDictionary<Guid, TheirPart> _parts;
    private readonly IReadOnlyDictionary<Guid, Guid> _secondAccounts;

    public Everybody(WhatThereWas there, ChartsOfTheYear charts, IReadOnlyDictionary<Guid, TheirPart> parts,
        IReadOnlyDictionary<Guid, Guid> secondAccounts, DateTimeOffset now)
    {
        (There, _parts, _secondAccounts) = (there, parts, secondAccounts);
        Today = DateOnly.FromDateTime(now.UtcDateTime);
        Crowd = new Crowd(charts, parts.Values.Select(part => part.Year).OfType<YearForOthers>()
            .Where(year => !secondAccounts.ContainsKey(year.Person)));
        _groups = new(() => new Groups(this));
    }

    public WhatThereWas There { get; }

    public DateOnly Today { get; }

    public Crowd Crowd { get; }

    public required IReadOnlyDictionary<Guid, RecapSummary> Recaps { get; init; }

    public void PutTogether()
    {
        _ = _groups.Value;
        Crowd.PutTogether();
    }

    public Guid? FirstAccountOf(Guid player)
    {
        return _secondAccounts.TryGetValue(player, out var first) ? first : null;
    }

    public IEnumerable<BestPass> BestPassesOn(MixEnum mix, Guid leavingOut)
    {
        return _parts.Where(player => player.Key != leavingOut && !_secondAccounts.ContainsKey(player.Key))
            .SelectMany(player => player.Value.BestPasses.GetValueOrDefault(mix) ?? []);
    }

    public ILookup<Guid, Guid> TopScores()
    {
        var passes = Crowd.People.SelectMany(person => (_parts[person.Person].BestPasses.GetValueOrDefault(MixEnum.Phoenix2) ?? [])
            .Select(pass => (person.Person, Pass: pass)));
        var top = BestPassesOn(MixEnum.Phoenix2, Guid.Empty).AggregateBy(pass => pass.ChartId, 0, (best, pass) => Math.Max(best, pass.Score))
            .ToDictionary();
        return passes.Where(pass => pass.Pass.Score == top[pass.Pass.ChartId]).ToLookup(pass => pass.Person, pass => pass.Pass.ChartId);
    }

    public PlayerType2026? TypeOf(Guid person)
    {
        return Recaps.GetValueOrDefault(person)?.Type;
    }

    public KindOfYear2026? YearOf(Guid person)
    {
        return Recaps.GetValueOrDefault(person)?.Year;
    }

    public Somebody SomebodyCalled(Guid person)
    {
        return new Somebody(person, TypeOf(person));
    }

    public Share PlayersWithFewerSteps(Guid person, int steps)
    {
        var others = Crowd.People.Where(other => other.Person != person).ToArray();
        return new Share(others.Count(other => other.Steps < steps), others.Length + 1);
    }

    public IReadOnlyDictionary<PlayerType2026, int> PlayersOfEachType(PlayersYear year, PlayerType2026 own)
    {
        return CountOf(WithARecap(year.Person).Select(person => person.Recap.Type).Append(own));
    }

    public IReadOnlyDictionary<KindOfYear2026, int> PlayersOfEachKind(PlayersYear year, KindOfYear2026 own)
    {
        return CountOf(WithARecap(year.Person).Select(person => person.Recap.Year).Append(own));
    }

    public int HoldersOf(Achievement2026 achievement)
    {
        return WithARecap().Count(person => person.Recap.Achievements.ContainsKey(achievement));
    }

    public Holders HoldersWith(PlayersYear year, RecapSummary own)
    {
        return HoldersAmong(WithARecap(year.Person).Append((year.InTheCrowd.Year, own)).ToArray());
    }

    public RecapShared InEveryDeck()
    {
        var people = WithARecap().ToArray();
        var holders = HoldersAmong(people);
        var rungs = people.Where(person => person.Year.IsOnPhoenix2).Select(person => person.Year.CoOpRung).OfType<int>().ToArray();
        return new RecapShared(people.Length)
        {
            PlayersOnPhoenix2 = holders.PlayersOnPhoenix2,
            PlayersOfEachType = CountOf(people.Select(person => person.Recap.Type)),
            PlayersOfEachKind = CountOf(people.Select(person => person.Recap.Year)),
            PlayersOnRise = holders.PlayersOnRise,
            BadgeHolders = holders.OfBadges,
            AchievementHolders = holders.OfAchievements,
            CoOpsByPlayers = TheirCoOps.ByPlayers(Crowd.Charts.ThereByTheEndOfIt.Where(TheirCoOps.IsACoOp)),
            CoOpTitleHolders = CoOpLadder.Rungs.Select((_, i) => rungs.Count(rung => rung > i)).ToArray(),
            UsualImport = UsualImportOf(people.Select(person => person.Year).Where(year => year.HasImportedOnASingleDay).ToArray()),
            Flags = _groups.Value.Flags,
            Communities = _groups.Value.Communities
        };
    }

    private IEnumerable<(YearForOthers Year, RecapSummary Recap)> WithARecap(Guid? leavingOut = null)
    {
        return Crowd.People.Where(person => person.Person != leavingOut && Recaps.ContainsKey(person.Person))
            .Select(person => (person, Recaps[person.Person]));
    }

    private static Holders HoldersAmong(IReadOnlyCollection<(YearForOthers Year, RecapSummary Recap)> people)
    {
        return new Holders(people.Count(person => person.Year.IsOnPhoenix2), people.Count(person => person.Year.IsOnRise),
            Badges.HoldersAmong(people.Select(person => person.Recap.Badges).ToArray()),
            Achievements.HoldersAmong(people.Select(person => person.Recap.Achievements).ToArray()));
    }

    private static UsualImport? UsualImportOf(IReadOnlyCollection<YearForOthers> people)
    {
        return people.Count == 0
            ? null
            : new UsualImport(MiddleOf(year => year.Plays), MiddleOf(year => year.PassedCharts), MiddleOf(year => year.Titles.Length));

        int MiddleOf(Func<YearForOthers, int> count)
        {
            return (int)Math.Round(Middle.Of(people.Select(year => (double)count(year))), MidpointRounding.AwayFromZero);
        }
    }

    private static IReadOnlyDictionary<T, int> CountOf<T>(IEnumerable<T?> people) where T : struct
    {
        return people.OfType<T>().CountBy(one => one).OrderByDescending(one => one.Value)
            .ToDictionary(one => one.Key, one => one.Value);
    }
}

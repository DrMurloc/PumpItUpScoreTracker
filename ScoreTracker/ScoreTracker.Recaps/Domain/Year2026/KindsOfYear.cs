using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class KindsOfYear
{
    private const int MostDaysInPercent = 15;

    private static readonly IReadOnlyList<KindThatStandsOut> WithFiftyPlays = new KindThatStandsOut[]
    {
        new(KindOfYear2026.TheRebuild, year => year is { PassedOnPhoenix: >= 10, OldCharts.Value: >= .5 },
            year => (year.OldCharts.Value, 0), year => WhatHappenedTo.Rebuild(year, 100)),
        new(KindOfYear2026.TheUpgrade,
            year => year is { PassedOnPhoenix: >= 10, RematchesWon: { All: >= 20, Value: >= .6 } },
            year => (year.RematchesWon.Value, 0), WhatHappenedTo.Upgrade),
        new(KindOfYear2026.TheBreakthrough,
            year => year.PassedOnPhoenix >= 10 && year.HigherThanOnPhoenix != null,
            year => (year.HigherThanOnPhoenix!.Levels, year.HoursOfSongs), WhatHappenedTo.Breakthrough),
        new(KindOfYear2026.NewGround, year => year is { PassedOnPhoenix: >= 10, OldCharts.TheRest.Value: >= .6 },
            year => (year.OldCharts.TheRest.Value, 0), year => WhatHappenedTo.NewGround(year, 100)),
        new(KindOfYear2026.TheGrudgeMatch, year => year.MostFailed is { Fails: >= 8 },
            year => (year.MostFailed!.Fails, 0), WhatHappenedTo.GrudgeMatch),
        new(KindOfYear2026.TheComeback, year => year is { DaysAwayFromPhoenix2: >= 28, SessionsWithAPass: >= 5 },
            year => (year.DaysAwayFromPhoenix2, 0), WhatHappenedTo.Comeback),
        new(KindOfYear2026.TheClimb,
            year => year is { PassedOnPhoenix: < 10, Climb.Levels: >= 2, SessionsWithAPass: >= 5 },
            year => (year.Climb!.Levels, year.HoursOfSongs), WhatHappenedTo.Climb),
        new(KindOfYear2026.TheMarathon, _ => true, year => (OwnDays.WithAPlayOnPhoenix2(year.Year.Player).Count, 0), WhatHappenedTo.Marathon)
    };

    private static readonly IReadOnlyList<Func<TheirYear, WhatHappened?>> FirstThatFits =
        new Func<TheirYear, WhatHappened?>[]
        {
            WhatHappenedTo.DebutThisYear,
            year => year.Year.HasFiftyPlays ? RebuildOrNewGround(year, 100) : null,
            WhatHappenedTo.Comeback,
            year => year.Year.HasFiftyPlays ? WhatHappenedTo.Climb(year) : null,
            WhatHappenedTo.DebutSinceJuly,
            year => year.Year.HasFiftyPlays ? null : WhatHappenedTo.Cameo(year),
            year => RebuildOrNewGround(year, 20)
        };

    private static readonly IReadOnlyList<KindThatStandsOut> OnPhoenixAlone = new KindThatStandsOut[]
    {
        new(KindOfYear2026.TheUpgrade,
            year => year.OnPhoenixAlone is { CanTellThisYearFromBefore: true, BeatenScores: >= 20, OldCharts.Value: >= .6 },
            year => (year.OnPhoenixAlone.BeatenScores, 0), WhatHappenedTo.UpgradeOnPhoenix),
        new(KindOfYear2026.NewGround,
            year => year.OnPhoenixAlone is { CanTellThisYearFromBefore: true, OldCharts.TheRest: { Part: >= 20, Value: >= .6 } },
            year => (year.OnPhoenixAlone.OldCharts.TheRest.Part, 0), WhatHappenedTo.NewGroundOnPhoenix),
        new(KindOfYear2026.TheBreakthrough,
            year => year.OnPhoenixAlone is { CanTellThisYearFromBefore: true, HigherThanBefore: not null },
            year => (year.OnPhoenixAlone.LevelsGained, 0), WhatHappenedTo.BreakthroughOnPhoenix),
        new(KindOfYear2026.TheClimb,
            year => year.OnPhoenixAlone is { CanTellThisYearFromBefore: true, LevelsGained: >= 1 },
            year => (year.OnPhoenixAlone.LevelsGained, 0), WhatHappenedTo.ClimbOnPhoenix),
        new(KindOfYear2026.TheHoldout,
            year => year.OnPhoenixAlone.SincePhoenix2 is { Plays: >= 10, Days: >= 2 } && !year.IsOnPhoenix2,
            year => (year.OnPhoenixAlone.SincePhoenix2!.Plays, 0), WhatHappenedTo.Holdout)
    };

    private static readonly IReadOnlyList<Func<TheirYear, WhatHappened?>> FirstThatFitsOnPhoenixAlone =
        new Func<TheirYear, WhatHappened?>[]
        {
            WhatHappenedTo.DebutOnPhoenix,
            year => year.OnPhoenixAlone.SincePhoenix2 is { Plays: >= 5 } ? WhatHappenedTo.Holdout(year) : null,
            WhatHappenedTo.HoldoutLastSeenAfterPhoenix2
        };

    private readonly IReadOnlyList<(Guid Person, DateTimeOffset At)> _firstOnRise;
    private readonly Field _onPhoenixAlone;
    private readonly Field _withFiftyPlays;

    public KindsOfYear(IReadOnlyCollection<WhereTheyStandOut> people)
    {
        _firstOnRise = people.Where(person => person.FirstOnRise != null)
            .Select(person => (person.Person, person.FirstOnRise!.Value)).ToArray();
        _withFiftyPlays = new Field(people.Where(person => person.HasFiftyPlays).ToArray());
        _onPhoenixAlone = new Field(people.Where(person => person is { HasFiftyPlays: false, PlayedPhoenix: true }).ToArray());
    }

    public static IReadOnlyDictionary<KindOfYear2026, (double, double)> TrueFor(TheirYear year)
    {
        return KindsTrueFor(year).ToDictionary(kind => kind.Key, kind => kind.StandsOutBy(year));
    }

    public WhatHappened Of(TheirYear year, KindOfYear2026? before = null)
    {
        if (WhatHappenedTo.Crossover(year) is { } crossover) return crossover;

        if (!year.IsOnPhoenix2 && year.Phoenix.Plays.Count > 0)
            return Choose(year, before, _onPhoenixAlone, FirstThatFitsOnPhoenixAlone) ?? WhatHappenedTo.LastDance(year);

        if (!year.IsOnPhoenix2 && year.ChartsOnRise > 0)
            return WhatHappenedTo.DebutOnRise(year, PlaceAmongRisePlayers(year));

        return Choose(year, before, year.Year.HasFiftyPlays ? _withFiftyPlays : null, FirstThatFits)
            ?? WhatHappenedTo.DebutOfSomebodyHereBefore(year);
    }

    private static WhatHappened? Choose(TheirYear year, KindOfYear2026? before, Field? field,
        IReadOnlyList<Func<TheirYear, WhatHappened?>> firstThatFits)
    {
        var standingOut = field?.FromTheBestPlace(year) ?? [];
        var stillTrue = before == null
            ? null
            : standingOut.Select(kind => kind.Tell).Concat(firstThatFits).Select(tell => tell(year))
                .FirstOrDefault(told => told?.Kind == before);
        return stillTrue ?? standingOut.FirstOrDefault()?.Tell(year)
            ?? firstThatFits.Select(tell => tell(year)).FirstOrDefault(told => told != null);
    }

    private static IEnumerable<KindThatStandsOut> KindsTrueFor(TheirYear year)
    {
        return (year.Year.HasFiftyPlays ? WithFiftyPlays : OnPhoenixAlone).Where(kind => kind.IsTrue(year));
    }

    private int PlaceAmongRisePlayers(TheirYear year)
    {
        return 1 + _firstOnRise.Count(other => other.Person != year.Year.Person && other.At < year.FirstOnRise);
    }

    private static WhatHappened? RebuildOrNewGround(TheirYear year, int passesOnPhoenix)
    {
        return year.OldCharts.Value >= .5
            ? WhatHappenedTo.Rebuild(year, passesOnPhoenix) ?? WhatHappenedTo.NewGround(year, passesOnPhoenix)
            : WhatHappenedTo.NewGround(year, passesOnPhoenix) ?? WhatHappenedTo.Rebuild(year, passesOnPhoenix);
    }

    private sealed class Field(IReadOnlyCollection<WhereTheyStandOut> people)
    {
        private readonly IReadOnlySet<Guid> _people = people.Select(person => person.Person).ToHashSet();

        private readonly ILookup<KindOfYear2026, (Guid Person, (double, double) By)> _trueFor = people
            .SelectMany(person => person.By.Select(kind => (kind.Key, By: (person.Person, kind.Value))))
            .ToLookup(kind => kind.Key, kind => kind.By);

        public IReadOnlyList<KindThatStandsOut> FromTheBestPlace(TheirYear year)
        {
            return KindsTrueFor(year).Select(kind => (Kind: kind, Place: PlaceOf(year, kind)))
                .Where(kind => kind.Kind.Key != KindOfYear2026.TheMarathon || kind.Place.Ahead * 100 < kind.Place.Everybody * MostDaysInPercent)
                .OrderBy(kind => (1 + kind.Place.Ahead + kind.Place.Alike / 2.0) / kind.Place.Everybody)
                .Select(kind => kind.Kind).ToArray();
        }

        private (int Ahead, int Alike, int Everybody) PlaceOf(TheirYear year, KindThatStandsOut kind)
        {
            var own = kind.StandsOutBy(year);
            var others = _trueFor[kind.Key].Where(other => other.Person != year.Year.Person).Select(other => other.By).ToArray();
            return (others.Count(by => by.CompareTo(own) > 0), others.Count(by => by == own),
                _people.Count + (_people.Contains(year.Year.Person) ? 0 : 1));
        }
    }

    private sealed record KindThatStandsOut(KindOfYear2026 Key, Func<TheirYear, bool> IsTrue,
        Func<TheirYear, (double, double)> StandsOutBy, Func<TheirYear, WhatHappened?> Tell);
}

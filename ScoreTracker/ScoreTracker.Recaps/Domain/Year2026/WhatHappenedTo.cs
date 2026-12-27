using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class WhatHappenedTo
{
    private const int PassesWonBack = 10;
    private const int PassesOfNewGround = 20;
    private const int PassesOfABreakthrough = 50;
    private const int DaysAway = 28;
    private const int DaysPlayedAfterwards = 4;
    private const int PlaysAfterwards = 20;
    private const int PassesOfAClimb = 20;
    private const int DaysOfAClimb = 60;
    private const int LevelsOfAClimb = 2;
    private const int PassesOfSomebodyHereBefore = 20;
    private const int ChartsWorthTelling = 10;
    private const int RematchesDrawn = 120;
    private const int ManyChartsOnRise = 50;

    private static readonly DateTimeOffset TheYearStarts = RecapEditions.Year2026.From;
    private static readonly DateTimeOffset July = new(2026, 7, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly TwoWeeksAfterPhoenix2 = new(2026, 7, 23);

    public static WhatHappened? Rebuild(TheirYear year, int passesOnPhoenix)
    {
        return year.PassedOnPhoenix >= passesOnPhoenix && year.OldCharts.Part >= PassesWonBack
            ? new WhatHappened.TheRebuild(year.OldCharts.Part, year.RematchesWon.Part,
                SoFar(year.FirstDatedPasses.Where(pass => year.Phoenix.HasPassed(pass.Chart))))
            : null;
    }

    public static WhatHappened? NewGround(TheirYear year, int passesOnPhoenix)
    {
        return year.PassedOnPhoenix >= passesOnPhoenix && year.OldCharts.All >= PassesOfNewGround
            ? new WhatHappened.NewGround(year.OldCharts.TheRest.Part, year.OldCharts.All)
            : null;
    }

    public static WhatHappened Upgrade(TheirYear year)
    {
        return new WhatHappened.TheUpgrade(year.RematchesWon.All, year.RematchesWon.Part,
            year.Rematches.Take(RematchesDrawn).Select(rematch => rematch.PointsGained).ToArray());
    }

    public static WhatHappened? Breakthrough(TheirYear year)
    {
        if (year.PassedOnPhoenix < PassesOfABreakthrough || year.HigherThanOnPhoenix is not { } higher) return null;

        var atTheNewLevel = year.Phoenix2.Plays.Where(play => !play.IsBroken).Select(pass => pass.Chart)
            .Concat(year.Phoenix2.PassedCharts.Values.Select(passed => passed.Chart))
            .First(chart => chart.Type == higher.Type && chart.Level == higher.To);
        var played = year.DaysOnPhoenix2.Concat(year.OnPhoenixAlone.DaysWithAScore).Order().ToArray();
        return new WhatHappened.TheBreakthrough(higher.Type, higher.From, higher.To, atTheNewLevel.Id,
            year.HardestOfEachDay(higher.Type).Where(day => day.Level == higher.To).Select(day => (DateOnly?)day.Day).FirstOrDefault(),
            played.Length > 0 ? played[0] : null, played.Length > 0 ? played[^1] : null);
    }

    public static WhatHappened GrudgeMatch(TheirYear year)
    {
        return new WhatHappened.TheGrudgeMatch(year.MostFailed!.Chart.Id, year.MostFailed.Passes);
    }

    public static WhatHappened? Comeback(TheirYear year)
    {
        var days = year.DaysOnEither;
        var away = TheirYear.LongestWait(days);
        if (away < DaysAway) return null;

        var back = days.Zip(days.Skip(1)).First(days => days.Second.DayNumber - days.First.DayNumber == away).Second;
        var onPhoenix2 = year.Phoenix2.DatedPlays.Count(play => TheirYear.DayOf(play.At) >= back);
        if (days.Count(day => day >= back) < DaysPlayedAfterwards || onPhoenix2 < PlaysAfterwards) return null;

        var drawn = year.OnPhoenixAlone.DaysWithAScore.Concat(days).Order().ToArray();
        return new WhatHappened.TheComeback(away, back,
            onPhoenix2 + year.Phoenix.DatedPlays.Count(play => TheirYear.DayOf(play.At) >= back), drawn[0], drawn[^1]);
    }

    public static WhatHappened? Climb(TheirYear year)
    {
        var passes = year.Phoenix2.DatedPlays.Where(play => !play.IsBroken && play.Chart.IsASingleOrDouble()).ToArray();
        return passes.Length >= PassesOfAClimb && (passes[^1].At - passes[0].At).TotalDays >= DaysOfAClimb
            && year.ClimbFromAFairStart() is { Levels: >= LevelsOfAClimb } climb
                ? new WhatHappened.TheClimb(climb.Type, climb.From, climb.To, year.HardestOfEachDay(climb.Type))
                : null;
    }

    public static WhatHappened Marathon(TheirYear year)
    {
        return new WhatHappened.TheMarathon(OwnDays.WithAPlayOnPhoenix2(year.Year.Player).Order().ToArray());
    }

    public static WhatHappened? DebutThisYear(TheirYear year)
    {
        return IsFirstSeenThisYear(year) && year.PassedOnPhoenix < PassesOfSomebodyHereBefore
            && year.Year.Player.Scores.OlderMixes.All(record => record.Mix != MixEnum.XX)
                ? Debut(year)
                : null;
    }

    public static WhatHappened? DebutSinceJuly(TheirYear year)
    {
        return year.Year.Player.FirstSeen >= July ? Debut(year) : null;
    }

    public static WhatHappened DebutOfSomebodyHereBefore(TheirYear year)
    {
        return Debut(year) with { WasHereBefore = true };
    }

    public static WhatHappened? Cameo(TheirYear year)
    {
        if (year.Phoenix2.Plays.Count == 0) return null;

        var lastOnPhoenix2 = year.DaysOnPhoenix2.Select(day => (DateOnly?)day).LastOrDefault();
        return new WhatHappened.TheCameo(year.Phoenix2.Plays.Count,
            year.Phoenix2.Sessions.Count > 0 ? year.Phoenix2.Sessions.Count : null,
            year.PassedOnPhoenix >= PassesOfSomebodyHereBefore ? year.PassedOnPhoenix : null,
            TheirYear.DaysOf(year.Phoenix.DatedPlays).Any(day => day > lastOnPhoenix2));
    }

    public static WhatHappened? Crossover(TheirYear year)
    {
        if (year.ChartsOnRise == 0 || !year.HasEverPlayedOnAPad) return null;

        return year.ChartsOnAPad == 0 || (year.ChartsOnRise >= ManyChartsOnRise && year.ChartsOnRise > year.ChartsOnAPad)
            ? new WhatHappened.TheCrossover(year.ChartsOnRise, year.ChartsOnAPad > 0)
            : null;
    }

    public static WhatHappened UpgradeOnPhoenix(TheirYear year)
    {
        return new WhatHappened.TheUpgradeOnPhoenix(year.OnPhoenixAlone.BeatenScores,
            ScoredCharts(year, year.OnPhoenixAlone.BeatenScores));
    }

    public static WhatHappened NewGroundOnPhoenix(TheirYear year)
    {
        var firstPasses = year.OnPhoenixAlone.OldCharts.TheRest.Part;
        return new WhatHappened.NewGroundOnPhoenix(firstPasses, ScoredCharts(year, firstPasses));
    }

    public static WhatHappened BreakthroughOnPhoenix(TheirYear year)
    {
        var higher = year.OnPhoenixAlone.HigherThanBefore!;
        return new WhatHappened.TheBreakthroughOnPhoenix(higher.Type, higher.From, higher.To, ScoredCharts(year))
        {
            FirstChartWhenNotTheirHardestOfAll = year.OnPhoenixAlone.IsTheirHardestOfAll
                ? null
                : year.Phoenix.Plays.First(play => !play.IsBroken && play.Chart.Type == higher.Type
                    && play.Chart.Level == higher.To).Chart.Id
        };
    }

    public static WhatHappened ClimbOnPhoenix(TheirYear year)
    {
        var ratings = year.Year.Player.PhoenixRatings;
        return new WhatHappened.TheClimbOnPhoenix(ratings.LastBeforeTheTime!.CompetitiveLevel, ratings.LastInIt!.CompetitiveLevel,
            ScoredCharts(year));
    }

    public static WhatHappened Holdout(TheirYear year)
    {
        var since = year.OnPhoenixAlone.SincePhoenix2;
        return new WhatHappened.TheHoldout(year.OnPhoenixAlone.DaysWithAScore, since, ScoredCharts(year, since?.Plays));
    }

    public static WhatHappened? HoldoutLastSeenAfterPhoenix2(TheirYear year)
    {
        return year.OnPhoenixAlone.DaysWithAScore[^1] >= TwoWeeksAfterPhoenix2
            ? new WhatHappened.TheHoldout(year.OnPhoenixAlone.DaysWithAScore, null, ScoredCharts(year))
            : null;
    }

    public static WhatHappened LastDance(TheirYear year)
    {
        var days = year.OnPhoenixAlone.DaysWithAScore;
        var passed = year.PassedOnPhoenix >= ChartsWorthTelling ? year.PassedOnPhoenix : (int?)null;
        return new WhatHappened.TheLastDance(days[^1], passed, ScoredCharts(year, passed), days.Count);
    }

    public static WhatHappened? DebutOnPhoenix(TheirYear year)
    {
        return IsFirstSeenThisYear(year)
            ? new WhatHappened.TheDebut(EachDay(year.OnPhoenixAlone.DaysWithAScore))
            : null;
    }

    public static WhatHappened DebutOnRise(TheirYear year, int place)
    {
        return new WhatHappened.TheDebut(Array.Empty<SoFar>())
        {
            WasHereBefore = !IsFirstSeenThisYear(year), PlaceAmongRisePlayers = place
        };
    }

    private static WhatHappened.TheDebut Debut(TheirYear year)
    {
        var passes = SoFar(year.FirstDatedPasses.Where(pass => !year.Phoenix.HasPassed(pass.Chart)));
        return new WhatHappened.TheDebut(passes.Count > 2 ? passes : EachDay(year.OnPhoenixAlone.DaysWithAScore))
        {
            FirstPlay = year.Phoenix2.DatedPlays.FirstOrDefault() is { } first && !HadPlayedAnotherMixBy(year, first.At)
                ? new FirstPlay(first.Chart.Id, TheirYear.DayOf(first.At))
                : null
        };
    }

    private static bool HadPlayedAnotherMixBy(TheirYear year, DateTimeOffset moment)
    {
        return year.Year.Player.LastDatedPhoenixPlayBefore != null
            || year.OnAKeyboard.Append(year.Phoenix).SelectMany(mix => mix.DatedPlays).Any(play => play.At < moment);
    }

    private static bool IsFirstSeenThisYear(TheirYear year)
    {
        return year.Year.Player.FirstSeen >= TheYearStarts;
    }

    private static int? ScoredCharts(TheirYear year, int? alreadyTold = null)
    {
        return year.OnPhoenixAlone is { CanTellThisYearFromBefore: true, OldCharts.All: >= ChartsWorthTelling } on
            && on.OldCharts.All != alreadyTold
                ? on.OldCharts.All
                : null;
    }

    private static IReadOnlyList<SoFar> SoFar(IEnumerable<RecapPlay> passes)
    {
        var count = 0;
        return passes.GroupBy(pass => TheirYear.DayOf(pass.At))
            .Select(day => new SoFar(day.Key, count += day.Count())).ToArray();
    }

    private static IReadOnlyList<SoFar> EachDay(IReadOnlyList<DateOnly> days)
    {
        return days.Select((day, i) => new SoFar(day, i + 1)).ToArray();
    }
}

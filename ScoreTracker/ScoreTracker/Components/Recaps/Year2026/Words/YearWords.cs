using Microsoft.Extensions.Localization;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Recaps.Words;
using static ScoreTracker.Web.Components.Recaps.Words.SaidValue;
using Chart = ScoreTracker.SharedKernel.Models.Chart;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Words;

public static class YearWords
{
    public static string NameOf(this IStringLocalizer<App> L, KindOfYear2026 kind)
    {
        return kind switch
        {
            KindOfYear2026.TheDebut => L["The Debut"],
            KindOfYear2026.NewGround => L["New Ground"],
            KindOfYear2026.TheRebuild => L["The Rebuild"],
            KindOfYear2026.TheHoldout => L["The Holdout"],
            KindOfYear2026.TheBreakthrough => L["The Breakthrough"],
            KindOfYear2026.TheLastDance => L["The Last Dance"],
            KindOfYear2026.TheClimb => L["The Climb"],
            KindOfYear2026.TheComeback => L["The Comeback"],
            KindOfYear2026.TheUpgrade => L["The Upgrade"],
            KindOfYear2026.TheGrudgeMatch => L["The Grudge Match"],
            KindOfYear2026.TheMarathon => L["The Marathon"],
            KindOfYear2026.TheCameo => L["The Cameo"],
            KindOfYear2026.TheCrossover => L["The Crossover"],
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };
    }

    public static string MeaningOf(this IStringLocalizer<App> L, KindOfYear2026 kind)
    {
        return kind switch
        {
            KindOfYear2026.TheDebut => L["Their story here starts this year."],
            KindOfYear2026.NewGround => L["Left the old charts behind."],
            KindOfYear2026.TheRebuild => L["Went back for the old charts."],
            KindOfYear2026.TheHoldout => L["Stayed on Phoenix after Phoenix 2 came out."],
            KindOfYear2026.TheBreakthrough => L["Passed a level they never had before."],
            KindOfYear2026.TheLastDance => L["Last seen on Phoenix, before Phoenix 2 took over."],
            KindOfYear2026.TheClimb => L["Finished well above where they started."],
            KindOfYear2026.TheComeback => L["Away for a month, then back."],
            KindOfYear2026.TheUpgrade => L["Beat most of their old scores."],
            KindOfYear2026.TheGrudgeMatch => L["One chart took over."],
            KindOfYear2026.TheMarathon => L["On a pad more days than almost anyone."],
            KindOfYear2026.TheCameo => L["Stopped by Phoenix 2 for a few songs."],
            KindOfYear2026.TheCrossover => L["Moved from the pad to the keyboard."],
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };
    }

    public static Sentence OnTheCard(this IStringLocalizer<App> L, WhatHappened what)
    {
        return what switch
        {
            WhatHappened.TheDebut { WasHereBefore: true } => new Sentence(L["The year it really got going."]),
            WhatHappened.TheDebut => new Sentence(L["First year on PIU Scores."]),
            WhatHappened.TheComeback year => new Sentence(L["{0} days away, then back."], year.DaysAway),
            WhatHappened.TheUpgrade => new Sentence(L["Beat most of the old scores they went back to."]),
            _ => new Sentence(L.MeaningOf(what.Kind))
        };
    }

    public static IReadOnlyList<Sentence> LinesOf(this IStringLocalizer<App> L, WhatHappened what, OpenedRecap recap)
    {
        return Lines(L, what, recap).OfType<Sentence>().ToArray();
    }

    private static IEnumerable<Sentence?> Lines(IStringLocalizer<App> L, WhatHappened what, OpenedRecap recap)
    {
        return what switch
        {
            WhatHappened.TheDebut year =>
            [
                new Sentence(year.WasHereBefore
                    ? L["This is the year you really got going."]
                    : L["Your story here starts this year."]),
                year.FirstPlay is { } first && recap.ChartOn(MixEnum.Phoenix2, first.ChartId) is { } chart
                    ? new Sentence(L["First song on record: {0}, {1}."], chart, first.Day)
                    : null,
                year.PlaceAmongRisePlayers is { } place
                    ? new Sentence(L["You're the {0} player to bring Rise scores."], Place(place))
                    : null
            ],
            WhatHappened.NewGround year =>
            [
                new Sentence(L["You left the old charts behind."]),
                new Sentence(L["{0} of the {1} charts you passed on Phoenix 2 were ones you'd never passed before."],
                    year.NewCharts, year.PassedCharts)
            ],
            WhatHappened.NewGroundOnPhoenix year =>
            [
                new Sentence(L["You passed {0} charts for the first time."], Few(year.NewCharts)),
                Scored(L, year.ScoredCharts)
            ],
            WhatHappened.TheRebuild year =>
            [
                year.Better > 0
                    ? new Sentence(L["You've won back {0} old passes, and {1} came out better than before."],
                        Few(year.WonBack), Few(year.Better))
                    : new Sentence(L["You've won back {0} old passes."], Few(year.WonBack))
            ],
            WhatHappened.TheHoldout year =>
            [
                new Sentence(L["Phoenix 2 came out. You stayed."]),
                Stayed(L, year),
                Scored(L, year.ScoredCharts)
            ],
            WhatHappened.TheBreakthrough year =>
            [
                Higher(L, year.Type, year.Before, year.Now, recap.ChartOn(MixEnum.Phoenix2, year.FirstChartId))
            ],
            WhatHappened.TheBreakthroughOnPhoenix year =>
            [
                Higher(L, year.Type, year.Before, year.Now, year.FirstChartWhenNotTheirHardestOfAll is { } first
                    ? recap.ChartOn(MixEnum.Phoenix, first)
                    : null),
                Scored(L, year.ScoredCharts)
            ],
            WhatHappened.TheLastDance year =>
            [
                new Sentence(year.LastSeen < WhatHappened.Phoenix2CameOut
                    ? L["Last seen on Phoenix in {0}, before Phoenix 2 came out."]
                    : L["Last seen on Phoenix in {0}, just as Phoenix 2 came out."], MonthOf(year.LastSeen)),
                year.PassedCharts is { } passed
                    ? new Sentence(L["{0} passed charts, right where you left them."], passed)
                    : null,
                Scored(L, year.ScoredCharts)
            ],
            WhatHappened.TheClimb year =>
            [
                new Sentence(L["You started at {0} and finished at {1}."], Level(year.Type, year.From),
                    Level(year.Type, year.To))
            ],
            WhatHappened.TheClimbOnPhoenix year =>
            [
                new Sentence(L["Your competitive level went from {0} to {1}."], year.From, year.To),
                Scored(L, year.ScoredCharts)
            ],
            WhatHappened.TheComeback year =>
            [
                new Sentence(L["{0} days without a step, on either game. Then, on {1}, you were back."], year.DaysAway,
                    year.BackOn),
                new Sentence(L["{0} plays since."], year.PlaysSince)
            ],
            WhatHappened.TheUpgrade year =>
            [
                new Sentence(L["You replayed {0} old charts and beat your old score on {1} of them."],
                    year.ReplayedCharts, year.BeatenScores)
            ],
            WhatHappened.TheUpgradeOnPhoenix year =>
            [
                new Sentence(L["You beat {0} of your own old scores."], year.BeatenScores),
                Scored(L, year.ScoredCharts)
            ],
            WhatHappened.TheGrudgeMatch year => [new Sentence(L["One chart took over."]), Fought(L, year, recap)],
            WhatHappened.TheMarathon year => [new Sentence(L["You were on a pad {0} days."], year.Days.Count)],
            WhatHappened.TheCameo year =>
            [
                StoppedBy(L, year),
                year.PhoenixPasses is { } passes
                    ? new Sentence(L["{0} Phoenix passes say you know your way around."], passes)
                    : null
            ],
            WhatHappened.TheCrossover year =>
            [
                new Sentence(L["You moved from the pad to the keyboard."]),
                OnTheKeyboard(L, year)
            ],
            _ => throw new ArgumentOutOfRangeException(nameof(what), what, null)
        };
    }

    private static Sentence? Scored(IStringLocalizer<App> L, int? charts)
    {
        return charts is { } scored ? new Sentence(L["You scored {0} charts this year."], Few(scored)) : null;
    }

    private static Sentence Stayed(IStringLocalizer<App> L, WhatHappened.TheHoldout year)
    {
        if (year.Since is not { } since)
            return new Sentence(L["Last seen on Phoenix on {0}."], year.DaysOnPhoenix[^1]);

        return new Sentence(since.Days == 1
            ? L["{0} plays on Phoenix since, over {1} day."]
            : L["{0} plays on Phoenix since, over {1} days."], since.Plays, Few(since.Days));
    }

    private static Sentence Higher(IStringLocalizer<App> L, ChartType type, int before, int now, Chart? chart)
    {
        if (chart == null)
            return new Sentence(L["Your hardest pass was {0}. Now it's {1}."], Level(type, before), Level(type, now));

        return new Sentence(type == ChartType.Single
            ? L["Your hardest singles pass on Phoenix was {0}. Now it's {1}: {2}."]
            : L["Your hardest doubles pass on Phoenix was {0}. Now it's {1}: {2}."], Level(type, before), Level(type, now),
            SongOf(chart));
    }

    private static Sentence? Fought(IStringLocalizer<App> L, WhatHappened.TheGrudgeMatch year, OpenedRecap recap)
    {
        if (recap.ChartOn(MixEnum.Phoenix2, year.ChartId) is not { } chart) return null;

        var passes = year.Passes.Count(isPassed => isPassed);
        return new Sentence(passes == 1 ? L["{0}: {1} fails, {2} pass."] : L["{0}: {1} fails, {2} passes."], chart,
            Few(year.Passes.Count - passes), Few(passes));
    }

    private static Sentence StoppedBy(IStringLocalizer<App> L, WhatHappened.TheCameo year)
    {
        return (year.Songs, year.Sessions) switch
        {
            (1, 1) => new Sentence(L["You stopped by Phoenix 2 for {0} song, in {1} session."], Few(1), Few(1)),
            (1, _) => new Sentence(L["You stopped by Phoenix 2 for {0} song."], Few(1)),
            (_, null) => new Sentence(L["You stopped by Phoenix 2 for {0} songs."], Few(year.Songs)),
            (_, 1) => new Sentence(L["You stopped by Phoenix 2 for {0} songs, in {1} session."], Few(year.Songs), Few(1)),
            (_, { } sessions) => new Sentence(L["You stopped by Phoenix 2 for {0} songs, in {1} sessions."],
                Few(year.Songs), Few(sessions))
        };
    }

    private static Sentence OnTheKeyboard(IStringLocalizer<App> L, WhatHappened.TheCrossover year)
    {
        if (year.PlayedOnAPadToo)
            return new Sentence(L["{0} charts on Rise, more than on Phoenix and Phoenix 2 together."],
                year.ChartsOnRise);

        return new Sentence(year.ChartsOnRise == 1
            ? L["{0} chart on Rise, and none on a pad this year."]
            : L["{0} charts on Rise, and none on a pad this year."], Few(year.ChartsOnRise));
    }
}

using ScoreTracker.Domain.Services;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class TheYearInNumbers
{
    public static int StepsOf(RecapPlayer player)
    {
        return StepsOf(player.OnEveryMix().SelectMany(mix => mix.Plays));
    }

    public static NumbersSlide? Of(TheirYear year, WhatHappened what, Morning morning)
    {
        var player = year.Year.Player;
        var mixes = player.OnEveryMix().Where(mix => mix.Plays.Count > 0).ToArray();
        if (mixes.Length == 0) return null;

        var plays = mixes.SelectMany(mix => mix.Plays).ToArray();
        var charts = plays.Select(play => play.Chart).DistinctBy(chart => chart.Id).ToArray();
        var scores = mixes.SelectMany(mix => mix.Plays.Where(play => play is { IsBroken: false, Score: not null })
            .Select(pass => (mix.Mix, Score: PhoenixScore.From(pass.Score!.Value)))).ToArray();
        var platesOf = year.IsOnRiseAlone && player.Scores.Mixes.ContainsKey(MixEnum.Rise) ? MixEnum.Rise : MixEnum.Phoenix2;
        var fewer = morning.PlayersWithFewerSteps(year.Year.Person, StepsOf(plays));
        return new NumbersSlide(MixesOf(mixes), TheStart.IsOnAKeyboard(year, what))
        {
            PercentOfPlayersWithFewerSteps = fewer.Part * 2 >= fewer.All ? fewer.InWholePercent : null,
            Judged = JudgedOf(plays),
            LongestCombo = LongestComboOf(mixes),
            Passes = plays.Count(play => !play.IsBroken),
            Grades = CountOf(scores.Select(score => score.Score.LetterGradeFor(score.Mix))),
            PlatesOf = platesOf,
            Plates = CountOf(mixes.Where(mix => MixProfiles.For(mix.Mix).Awards == MixProfiles.For(platesOf).Awards)
                .SelectMany(mix => mix.Plays).Where(play => !play.IsBroken).Select(pass => pass.Plate).OfType<PhoenixPlate>()),
            Time = TimeOf(player, mixes, what),
            Levels = plays.Select(play => play.Chart).Where(chart => !TheirCoOps.IsACoOp(chart))
                .GroupBy(KindOf).OrderBy(kind => kind.Key)
                .ToDictionary(kind => kind.Key, kind => CountOf(kind.Select(chart => (int)chart.Level))),
            CoOps = plays.Count(play => TheirCoOps.IsACoOp(play.Chart)),
            Songs = charts.Select(chart => chart.Song.Name).Distinct().Count(),
            Charts = charts.Length,
            Artists = CreditsAmong(charts.Select(chart => (Name?)chart.Song.Artist)),
            StepArtists = CreditsAmong(charts.Select(chart => chart.StepArtist)),
            PerfectGames = plays.Count(play => play.IsAPerfectGame),
            WithoutABadOrAMiss = plays.Count(play => play is { IsBroken: false, Judgements: { Bads: 0, Misses: 0 } }),
            Points = scores.Sum(score => (long)(int)score.Score)
        };
    }

    private static IReadOnlyList<MixInNumbers> MixesOf(IReadOnlyList<PlayerOnMix> mixes)
    {
        var inOrder = mixes.OrderByDescending(mix => mix.Plays.Count).ThenByDescending(mix => mix.Mix.DisplayOrder())
            .Select(mix => new MixInNumbers(mix.Mix, mix.Plays.Count, StepsOf(mix.Plays), InMinutes(TimeSpent.WithASongOn(mix.Plays))))
            .ToArray();
        var together = InMinutes(TimeSpent.WithASongOn(mixes.SelectMany(mix => mix.Plays)));
        var others = inOrder.Skip(1).Sum(mix => mix.Minutes);
        return inOrder.Select((mix, i) => i == 0 ? mix with { Minutes = together - others } : mix).ToArray();
    }

    private static JudgedPlays? JudgedOf(IEnumerable<RecapPlay> plays)
    {
        var judged = plays.Select(play => play.Judgements).OfType<JudgementCounts>().ToArray();
        return judged.Length == 0
            ? null
            : new JudgedPlays(judged.Length, judged.Sum(play => play.Perfects), judged.Sum(play => play.Greats),
                judged.Sum(play => play.Goods), judged.Sum(play => play.Bads), judged.Sum(play => play.Misses));
    }

    private static LongestCombo? LongestComboOf(IEnumerable<PlayerOnMix> mixes)
    {
        return mixes.SelectMany(mix => mix.Plays.Where(play => play.Judgements?.MaxCombo != null)
                .Select(play => (mix.Mix, play.Chart, Combo: play.Judgements!.MaxCombo!.Value)))
            .OrderByDescending(play => play.Combo).ThenBy(play => play.Chart.FullName(), StringComparer.Ordinal)
            .Select(play => new LongestCombo(play.Combo, play.Mix, play.Chart.Id)).FirstOrDefault();
    }

    private static TimeInNumbers? TimeOf(RecapPlayer player, IReadOnlyList<PlayerOnMix> mixes, WhatHappened what)
    {
        var plays = DatedPlaysOf(mixes);
        if (plays.Count == 0) return null;

        var sessions = PlayerOnMix.SessionsOf(plays);
        var days = OwnDays.OnEveryMix(player, sessions);
        var onAPad = PlayerOnMix.SessionsOf(DatedPlaysOf(mixes.Where(mix => MixProfiles.For(mix.Mix).Platform == Platform.Pad)));
        var months = plays.GroupBy(play => PlayDay.Of(play.At)).GroupBy(day => (day.Key.Year, day.Key.Month), day => day.Count())
            .Select(month => new MonthInNumbers(month.Key.Month, month.Sum())).ToArray();
        return new TimeInNumbers(plays.Count, sessions.Count)
        {
            Days = days.Count >= DaysToldBy(what) ? days.Count : null,
            MinutesAtTheArcade = onAPad.Count > 0 ? InMinutes(TimeSpent.In(onAPad)) : null,
            LongestSession = sessions.Count > 1
                ? sessions.OrderByDescending(TimeSpent.In).ThenByDescending(session => session.Count)
                    .Select(session => new SessionInNumbers(InMinutes(TimeSpent.In(session)), session.Count, StepsOf(session))).First()
                : null,
            DayWithTheMostSteps = days.Count > 1
                ? days.Select(day => new DayInNumbers(day.Key, StepsOf(day))).OrderByDescending(day => day.Steps).ThenBy(day => day.Day).First()
                : null,
            Months = months.Length > 1 ? months : []
        };
    }

    private static int DaysToldBy(WhatHappened what)
    {
        return what switch
        {
            WhatHappened.TheMarathon marathon => marathon.Days.Count,
            WhatHappened.TheHoldout { Since: { } since } => since.Days,
            _ => 0
        };
    }

    private static IReadOnlyList<RecapPlay> DatedPlaysOf(IEnumerable<PlayerOnMix> mixes)
    {
        return mixes.SelectMany(mix => mix.DatedPlays).OrderBy(play => play.At).ToArray();
    }

    private static ChartType KindOf(Chart chart)
    {
        return chart.Type switch
        {
            ChartType.SinglePerformance => ChartType.Single,
            ChartType.DoublePerformance => ChartType.Double,
            var type => type
        };
    }

    private static int CreditsAmong(IEnumerable<Name?> credits)
    {
        return credits.Where(credit => credit != null && credit != Artists.NoCredit).Distinct().Count();
    }

    private static int StepsOf(IEnumerable<RecapPlay> plays)
    {
        return plays.Sum(play => play.Steps ?? 0);
    }

    private static int InMinutes(TimeSpan time)
    {
        return (int)Math.Round(time.TotalMinutes, MidpointRounding.AwayFromZero);
    }

    private static IReadOnlyDictionary<T, int> CountOf<T>(IEnumerable<T> all) where T : notnull
    {
        return all.CountBy(one => one).OrderByDescending(one => one.Key).ToDictionary(one => one.Key, one => one.Value);
    }
}

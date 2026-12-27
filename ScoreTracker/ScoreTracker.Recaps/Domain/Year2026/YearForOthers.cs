using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed record YearForOthers
{
    private const int HardLevel = 24;

    public required Guid Person { get; init; }

    public required Name? Country { get; init; }

    public required double Level { get; init; }

    public required Name[] Titles { get; init; }

    public required int? CoOpRung { get; init; }

    public required int Steps { get; init; }

    public required bool HasImportedOnASingleDay { get; init; }

    public required bool IsOnPhoenix2 { get; init; }

    public required int Plays { get; init; }

    public required int DatedPlays { get; init; }

    public required int PassedCharts { get; init; }

    public required int PerfectGames { get; init; }

    public required int HardPasses { get; init; }

    public required OnAChart[] Charts { get; init; }

    public required Finish[] Finishes { get; init; }

    public required JudgedRun[] HardFirstPasses { get; init; }

    public required JudgedRun[] LostRuns { get; init; }

    public required FinishedRun[] FinishedRuns { get; init; }

    public required Favorite[] Favorites { get; init; }

    public required PoolStretch[] Pool { get; init; }

    public required IReadOnlyDictionary<Badge2026, MeasuredBadge> Badges { get; init; }

    public required IReadOnlyDictionary<Badge2026, Share> Shares { get; init; }

    public required Share WeeksOfTheWeeklyCharts { get; init; }

    public required Share RematchesWon { get; init; }

    public required DateOnly[] DaysForTheFlag { get; init; }

    public required DateOnly[] DaysOnPhoenix2 { get; init; }

    public required DateTimeOffset? FirstDatedPlay { get; init; }

    public required DateTimeOffset? FirstPlayWithoutADate { get; init; }

    public required Guid[] WorldBoards { get; init; }

    public required (Guid ChartId, DateTimeOffset Week)[] WeeksInFirst { get; init; }

    public required bool PlayedPhoenix { get; init; }

    public required bool IsOnRise { get; init; }

    public required DateTimeOffset? FirstOnRise { get; init; }

    public required IReadOnlyDictionary<KindOfYear2026, (double, double)> StandsOutBy { get; init; }

    public bool HasFiftyPlays => Plays >= PlayersYear.EnoughPlays;

    public static YearForOthers Of(TheirYear year)
    {
        var (player, phoenix2) = (year.Year.Player, year.Phoenix2);
        var passed = phoenix2.PassedCharts.Values;
        return new YearForOthers
        {
            Person = player.Id,
            Country = player.Country,
            Level = player.Ratings?.CompetitiveLevel ?? 0,
            Titles = player.Titles.ToArray(),
            CoOpRung = TheirCoOps.RungOf(player),
            Steps = TheYearInNumbers.StepsOf(year),
            HasImportedOnASingleDay = TheStart.HasImportedOnASingleDay(player),

            IsOnPhoenix2 = player.Scores.Mixes.ContainsKey(MixEnum.Phoenix2),
            Plays = phoenix2.Plays.Count,
            DatedPlays = phoenix2.DatedPlays.Count,
            PassedCharts = phoenix2.PassedCharts.Count,
            PerfectGames = passed.Count(chart => chart.BestScore == RecapPlay.PerfectScore),
            HardPasses = passed.Count(chart => chart.Chart.IsASingleOrDouble() && chart.Chart.Level >= HardLevel),
            Charts = ChartsOf(phoenix2),
            Finishes = phoenix2.DatedPlays.Where(play => play.IsFromAnImport).Select(Finish.Of).ToArray(),
            HardFirstPasses = JudgedRuns.HardFirstPassesOf(phoenix2).Select(JudgedRun.Of).ToArray(),
            LostRuns = JudgedRuns.LostRunsOf(phoenix2).Select(JudgedRun.Of).ToArray(),
            FinishedRuns = JudgedRuns.FinishedOf(phoenix2).Select(FinishedRun.Of).ToArray(),
            Favorites = WhatTheyPick.FavoritesOf(year.Year).ToArray(),
            Pool = PumbilityHabit.InStretches(PumbilityPool.PlaysOnceItIsFull(phoenix2)),
            Badges = Year2026.Badges.OfTheirOwnPlays(year.Year),
            Shares = MostPeople.SharesOf(year.Year),
            WeeksOfTheWeeklyCharts = WhatTheyPick.WeeksOfTheWeeklyCharts(year.Year),
            RematchesWon = year.RematchesWon,

            DaysForTheFlag = OwnDays.WithAPlayForTheFlag(player).ToArray(),
            DaysOnPhoenix2 = OwnDays.WithAPlayOnPhoenix2(player).ToArray(),
            FirstDatedPlay = OwnDays.FirstPlayOnPhoenix2(player)?.At,
            FirstPlayWithoutADate = phoenix2.Plays.FirstOrDefault(play => !play.HasADate)?.At,
            WorldBoards = player.WorldBoards.ToArray(),
            WeeksInFirst = player.PlacesInTheWorld.SelectMany(place => place.WeeksInFirst.Select(week => (place.ChartId, week))).ToArray(),

            PlayedPhoenix = year.Phoenix.Plays.Count > 0,
            IsOnRise = year.ChartsOnRise > 0,
            FirstOnRise = year.FirstOnRise,
            StandsOutBy = KindsOfYear.TrueFor(year)
        };
    }
    public OnAChart? On(Guid chartId)
    {
        var place = Array.BinarySearch(Charts, new OnAChart { ChartId = chartId });
        return place < 0 ? null : Charts[place];
    }

    public bool HasPassed(Guid chartId)
    {
        return On(chartId) is { IsPassed: true };
    }

    public bool HasTried(Guid chartId)
    {
        return On(chartId) is { IsTried: true };
    }

    public bool HadScoredBefore(DateTimeOffset moment)
    {
        return FirstDatedPlay?.ToUnixTimeSeconds() < moment.ToUnixTimeSeconds() || FirstPlayWithoutADate < moment;
    }

    private static OnAChart[] ChartsOf(PlayerOnMix player)
    {
        var plays = player.Plays.ToLookup(play => play.Chart.Id);
        var firstTries = FirstTries.Of(player).ToDictionary(first => first.Chart.Id, first => !first.IsBroken);
        var sessions = WhatTheyPick.ChartsOfEachSession(player).CountBy(chart => chart.Chart.Id).ToDictionary();
        return plays.Select(chart => chart.Key).Union(player.PassedCharts.Keys).Order()
            .Select(chart => new OnAChart(chart, player.PassedCharts.ContainsKey(chart), plays.Contains(chart),
                sessions.GetValueOrDefault(chart), firstTries.TryGetValue(chart, out var isPass) ? isPass : null,
                plays[chart].FirstOrDefault(play => !play.IsBroken)?.At, plays[chart].FirstOrDefault(play => play.IsAFail)?.At))
            .ToArray();
    }
}

internal readonly record struct OnAChart(Guid ChartId, bool IsPassed, bool IsTried, int Sessions, bool? IsPassedAtTheFirstTry,
    DateTimeOffset? PassedAt, DateTimeOffset? FailedAt) : IComparable<OnAChart>
{
    public int CompareTo(OnAChart other)
    {
        return ChartId.CompareTo(other.ChartId);
    }
}

internal readonly record struct Finish(long At, Guid ChartId, int? Score, int? Perfects, bool IsBroken)
{
    public bool IsAPerfectGame => !IsBroken && Score == RecapPlay.PerfectScore;

    public bool IsAJudgedPerfectGame => IsAPerfectGame && Perfects != null;

    public static Finish Of(RecapPlay play)
    {
        return new Finish(play.At.UtcTicks, play.Chart.Id, play.Score, play.Judgements?.Perfects, play.IsBroken);
    }
}

internal readonly record struct Favorite(Name Artist, double Share);

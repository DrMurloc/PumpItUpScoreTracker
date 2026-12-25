using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class PlaysOfAMember
{
    private const int HardLevel = 24;
    private const int RematchesToJudge = 20;

    public static readonly IReadOnlyDictionary<GroupBoard2026, Func<TheirYear, Member, double>> Numbers =
        new Dictionary<GroupBoard2026, Func<TheirYear, Member, double>>
        {
            [GroupBoard2026.PerfectGames] = (year, _) =>
                year.Phoenix2.PassedCharts.Values.Count(passed => passed.BestScore == RecapPlay.PerfectScore),
            [GroupBoard2026.HardPasses] = (year, _) => year.Phoenix2.PassedCharts.Values
                .Count(passed => passed.Chart.IsASingleOrDouble() && passed.Chart.Level >= HardLevel),
            [GroupBoard2026.Songs] = (year, _) => year.Phoenix2.DatedPlays.Count,
            [GroupBoard2026.Days] = (_, member) => member.DaysOnPhoenix2.Count
        };

    public static readonly IReadOnlyDictionary<GroupBoard2026, Func<TheirYear, double?>> Shares =
        new Dictionary<GroupBoard2026, Func<TheirYear, double?>>
        {
            [GroupBoard2026.FullSongsAndRemixes] = Measured(Badge2026.AreWeThereYet),
            [GroupBoard2026.Hardmode] = Measured(Badge2026.EasyModeIsRightThere),
            [GroupBoard2026.KPop] = Measured(Badge2026.MainDancer),
            [GroupBoard2026.CoOps] = Measured(Badge2026.WhosGotPlayer2),
            [GroupBoard2026.SkippedCharts] = Measured(Badge2026.BeforeItWasCool),
            [GroupBoard2026.NewCharts] = Measured(Badge2026.NoSecondDates),
            [GroupBoard2026.Revenge] = Measured(Badge2026.ThisIsntOver),
            [GroupBoard2026.TitleCharts] = Measured(Badge2026.WillDanceForTitles),
            [GroupBoard2026.WeeklyCharts] = year => year.Year.HasFiftyPlays
                && WhatTheyPick.WeeksOfTheWeeklyCharts(year.Year) is { All: > 0 } weeks
                    ? weeks.Value
                    : null,
            [GroupBoard2026.SongsFromBeforeFiesta] = Measured(Badge2026.BanYaRaisedYouRight),
            [GroupBoard2026.PlayedTogether] = Measured(Badge2026.JoinedAtTheBar),
            [GroupBoard2026.OldScoresBeaten] = year => year.RematchesWon is { All: >= RematchesToJudge } won ? won.Value : null
        };

    private readonly IReadOnlyDictionary<GroupBoard2026, double> _numbers;
    private readonly IReadOnlyDictionary<GroupBoard2026, double?> _shares;

    public PlaysOfAMember(TheirYear year, Member member, BestPasses everybodys)
    {
        var passed = year.Phoenix2.PassedCharts.Values;
        Member = member;
        Country = year.Year.Player.Country?.ToString();
        Songs = year.Phoenix2.DatedPlays.Count;
        WorldBoards = year.Year.Player.WorldBoards.ToArray();
        BestScores = passed.Where(chart => chart.BestScore is { } score && everybodys.HasNothingAbove(chart.Chart.Id, score, member.Id))
            .Select(chart => chart.Chart.Id).ToArray();
        FirstPasses = year.FirstDatedPasses.Select(pass => (pass.Chart.Id, pass.At.ToUnixTimeSeconds())).ToArray();
        CoOps = passed.Where(chart => chart.Chart.Type == ChartType.CoOp).Select(chart => chart.Chart.Id).ToArray();
        _numbers = Numbers.ToDictionary(board => board.Key, board => board.Value(year, member));
        _shares = Shares.ToDictionary(board => board.Key, board => board.Value(year));
    }

    public Member Member { get; }

    public string? Country { get; }

    public int Songs { get; }

    public IReadOnlyList<Guid> WorldBoards { get; }

    public IReadOnlyList<Guid> BestScores { get; }

    public IReadOnlyList<(Guid ChartId, long At)> FirstPasses { get; }

    public IReadOnlyList<Guid> CoOps { get; }

    public double NumberOn(GroupBoard2026 board)
    {
        return _numbers[board];
    }

    public double? ShareOn(GroupBoard2026 board)
    {
        return _shares[board];
    }

    private static Func<TheirYear, double?> Measured(Badge2026 badge)
    {
        return year => year.Year.Measured(badge)?.Value;
    }
}

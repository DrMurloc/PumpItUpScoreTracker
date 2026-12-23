using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Domain;

internal enum PlayerNumberKind
{
    ArrowsPressed,
    Steps,
    Perfects,
    Bads,
    Misses,
    TimePlayed,
    Plays,
    JudgedPlays,
    FullImports,
    DaysPlayed,
    StageBreaks,
    RoughGames,
    MostTries,
    LongestStreak,
    StreakLowestLevel,
    StreakHighestLevel,
    PerfectGames,
    FullCombos,
    CoOpPasses,
    ChartFirsts,
    ChartsPlayed,
    ChartsThatCount,
    WeeklyCharts,
    BestWeek,
    DailyStep,
    MostPlayedChart,
    RarestPass,
    BestChartPlacement,
    PadAndKeyboard,
    ClosestCall,
    BiggestJump,
    BiggestDay
}

internal static class PlayerNumberKinds
{
    public static bool IsOn(this PlayerNumberKind kind, MixEnum mix)
    {
        return mix.HasPumbility() && kind switch
        {
            PlayerNumberKind.RoughGames or PlayerNumberKind.StageBreaks or PlayerNumberKind.FullImports
                or PlayerNumberKind.RarestPass => mix.HasOfficialSite(),
            PlayerNumberKind.BestChartPlacement => MixProfiles.For(mix).GradeLadder == GradeLadder.Rise,
            PlayerNumberKind.PadAndKeyboard =>
                MixProfiles.For(mix) is { Platform: Platform.Keyboard, GradeLadder: GradeLadder.Phoenix2 },
            PlayerNumberKind.Misses => !mix.HasOfficialSite(),
            PlayerNumberKind.FullCombos => MixProfiles.For(mix).Awards == AwardSet.RiseMarks,
            PlayerNumberKind.CoOpPasses => MixProfiles.For(mix).ChartTypes.Contains(ChartType.CoOp),
            PlayerNumberKind.WeeklyCharts or PlayerNumberKind.BestWeek or PlayerNumberKind.DailyStep =>
                mix.HasWeeklyBoard(),
            _ when kind.IsCountedForEveryoneAtOnce() => !mix.HasOfficialBoards(),
            _ => true
        };
    }

    public static bool IsCountedForEveryoneAtOnce(this PlayerNumberKind kind)
    {
        return kind is PlayerNumberKind.ChartFirsts or PlayerNumberKind.ChartsPlayed
            or PlayerNumberKind.ChartsThatCount or PlayerNumberKind.BestChartPlacement;
    }
}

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
    DaysPlayed,
    StageBreaks,
    RoughGames,
    MostTries,
    LongestStreak,
    StreakLowestLevel,
    StreakHighestLevel,
    PerfectGames,
    FullCombos,
    CoOpPasses
}

internal static class PlayerNumberKinds
{
    public static bool IsOn(this PlayerNumberKind kind, MixEnum mix)
    {
        return mix.HasPumbility() && kind switch
        {
            PlayerNumberKind.RoughGames or PlayerNumberKind.StageBreaks => mix.HasOfficialSite(),
            PlayerNumberKind.Misses => !mix.HasOfficialSite(),
            PlayerNumberKind.FullCombos => MixProfiles.For(mix).Awards == AwardSet.RiseMarks,
            PlayerNumberKind.CoOpPasses => MixProfiles.For(mix).ChartTypes.Contains(ChartType.CoOp),
            _ => true
        };
    }
}

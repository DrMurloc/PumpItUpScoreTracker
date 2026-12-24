using Microsoft.Extensions.Localization;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.Leaderboards;

public static class NumberBoards
{
    private static readonly IReadOnlyDictionary<string, LeaderboardKind> ByAddress =
        new Dictionary<string, LeaderboardKind>(StringComparer.OrdinalIgnoreCase)
        {
            ["Arrows"] = LeaderboardKind.ArrowsPressed,
            ["Time"] = LeaderboardKind.TimePlayed,
            ["Plays"] = LeaderboardKind.Plays,
            ["Days"] = LeaderboardKind.DaysPlayed,
            ["Perfects"] = LeaderboardKind.Perfects,
            ["Streak"] = LeaderboardKind.LongestStreak,
            ["PerfectGames"] = LeaderboardKind.PerfectGames,
            ["Passed"] = LeaderboardKind.ChartsPassed,
            ["FullCombos"] = LeaderboardKind.FullCombos,
            ["Bads"] = LeaderboardKind.Bads,
            ["Misses"] = LeaderboardKind.Misses,
            ["RoughGames"] = LeaderboardKind.RoughGames,
            ["StageBreaks"] = LeaderboardKind.StageBreaks,
            ["Tries"] = LeaderboardKind.MostTries
        };

    private static readonly IReadOnlyDictionary<LeaderboardKind, string> Addresses =
        ByAddress.ToDictionary(number => number.Value, number => $"{LeaderboardsFrame.Numbers}/{number.Key}");

    public static LeaderboardKind? Find(string address)
    {
        return ByAddress.TryGetValue(address, out var number) ? number : null;
    }

    public static string AddressOf(LeaderboardKind number)
    {
        return Addresses[number];
    }

    public static string TopGradeOn(MixEnum mix)
    {
        return PhoenixLetterGradeHelperMethods.LadderFor(mix)[^1].GetName();
    }

    public static string NameOf(LeaderboardKind number, MixEnum mix, IStringLocalizer<App> l)
    {
        return number switch
        {
            LeaderboardKind.ArrowsPressed => l["Arrows Pressed"],
            LeaderboardKind.TimePlayed => l["Time Played"],
            LeaderboardKind.Plays => l["Leaderboards: Plays"],
            LeaderboardKind.DaysPlayed => l["Days Played"],
            LeaderboardKind.Perfects => l["Perfects"],
            LeaderboardKind.LongestStreak => l["Longest {0} Streak", TopGradeOn(mix)],
            LeaderboardKind.PerfectGames => l["Perfect Games"],
            LeaderboardKind.ChartsPassed => l["Charts Passed"],
            LeaderboardKind.FullCombos => l["Full Combos"],
            LeaderboardKind.Bads => l["Bads"],
            LeaderboardKind.Misses => l["Misses"],
            LeaderboardKind.RoughGames => l["Rough Games"],
            LeaderboardKind.StageBreaks => l["Leaderboards: Stage Breaks"],
            LeaderboardKind.MostTries => l["Most Tries"],
            _ => throw new ArgumentOutOfRangeException(nameof(number), number, null)
        };
    }
}

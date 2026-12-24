using Microsoft.Extensions.Localization;
using ScoreTracker.Leaderboards.Contracts;

namespace ScoreTracker.Web.Components.Leaderboards;

public static class RankingBoards
{
    public const string Completion = "comp";
    public const string Hardmode = "hard";
    public const string CoOp = "coop";
    public const string ChartFirsts = "firsts";
    public const string DailyStep = "daily";
    public const string Singles = "sng";
    public const string Doubles = "dbl";

    public static string? KeyOf(LeaderboardKind board)
    {
        return board switch
        {
            LeaderboardKind.Completion => Completion,
            LeaderboardKind.Hardmode or LeaderboardKind.SinglesHardmode or LeaderboardKind.DoublesHardmode => Hardmode,
            LeaderboardKind.CoOp => CoOp,
            LeaderboardKind.ChartFirsts => ChartFirsts,
            LeaderboardKind.DailyStep => DailyStep,
            _ => null
        };
    }

    public static string AddressOf(LeaderboardKind board)
    {
        var page = board is LeaderboardKind.WeeklyCharts or LeaderboardKind.DailyStep
            ? LeaderboardsFrame.Challenges
            : LeaderboardsFrame.Rankings;
        return new LeaderboardAddress(page) { Board = KeyOf(board), Pool = PoolOf(board) }.ToString();
    }

    public static string NameOf(LeaderboardKind board, IStringLocalizer<App> l)
    {
        return board switch
        {
            LeaderboardKind.Pumbility => "PUMBILITY",
            LeaderboardKind.Completion => l["Leaderboards: Completion"],
            LeaderboardKind.Hardmode => l["Hardmode"],
            LeaderboardKind.CoOp => "CO-OP",
            LeaderboardKind.ChartFirsts => l["Chart #1s"],
            LeaderboardKind.WeeklyCharts => l["Weekly Charts"],
            LeaderboardKind.DailyStep => l["Daily Step"],
            LeaderboardKind.NetScore => l["Net Score"],
            _ => throw new ArgumentOutOfRangeException(nameof(board), board, null)
        };
    }

    private static string? PoolOf(LeaderboardKind board)
    {
        return board switch
        {
            LeaderboardKind.SinglesPumbility or LeaderboardKind.SinglesHardmode => Singles,
            LeaderboardKind.DoublesPumbility or LeaderboardKind.DoublesHardmode => Doubles,
            _ => null
        };
    }
}

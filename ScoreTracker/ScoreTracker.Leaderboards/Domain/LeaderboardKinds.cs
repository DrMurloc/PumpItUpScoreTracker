using ScoreTracker.Domain.Services;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Domain;

internal static class LeaderboardKinds
{
    public static IReadOnlyList<LeaderboardKind> On(MixEnum mix, MixStandings standings)
    {
        return Enum.GetValues<LeaderboardKind>()
            .Where(board => board.IsOn(mix))
            .Where(board => board != LeaderboardKind.ChartFirsts ||
                            standings.Players.Any(p => board.FigureOf(p.Figures) > 0))
            .ToArray();
    }

    public static double FigureOf(this LeaderboardKind board, PlayerFigures figures)
    {
        return board switch
        {
            LeaderboardKind.Pumbility => figures.Pumbility,
            LeaderboardKind.SinglesPumbility => figures.SinglesPumbility,
            LeaderboardKind.DoublesPumbility => figures.DoublesPumbility,
            LeaderboardKind.Completion => figures.Completion,
            LeaderboardKind.Hardmode => figures.Hardmode,
            LeaderboardKind.SinglesHardmode => figures.SinglesHardmode,
            LeaderboardKind.DoublesHardmode => figures.DoublesHardmode,
            LeaderboardKind.CoOp => figures.CoOpCompletion,
            LeaderboardKind.ChartFirsts => figures.ChartFirsts,
            LeaderboardKind.WeeklyCharts => figures.WeeklyCharts,
            LeaderboardKind.DailyStep => figures.DailyStep,
            LeaderboardKind.NetScore => figures.Legacy?.NetScore ?? 0,
            _ => throw new ArgumentOutOfRangeException(nameof(board), board, null)
        };
    }

    public static IReadOnlyList<LeaderboardRow> Rank(this LeaderboardKind board, IEnumerable<SeenPlayer> players)
    {
        var listed = players.Where(p => board.FigureOf(p.Figures) > 0).OrderBy(p => p.User.Name).ToArray();
        var onMonday = Placements.Olympic(listed.Where(p => p.OnMonday.ContainsKey(board)),
                p => LeaderboardPlaces.Compared(p.OnMonday[board]))
            .ToDictionary(p => p.Item.User.Id, p => p.Place);
        return Placements.Olympic(listed,
                p => (LeaderboardPlaces.Compared(board.FigureOf(p.Figures)), board.TieBreakOf(p.Figures)))
            .Select(p => new LeaderboardRow(p.Place, p.Item.User, p.Item.Seen, board.FigureOf(p.Item.Figures),
                p.Item.Figures, onMonday.TryGetValue(p.Item.User.Id, out var place) ? place : null))
            .ToArray();
    }

    private static bool IsOn(this LeaderboardKind board, MixEnum mix)
    {
        return board switch
        {
            LeaderboardKind.NetScore => mix.UsesLegacyScoring(),
            LeaderboardKind.Hardmode or LeaderboardKind.SinglesHardmode or LeaderboardKind.DoublesHardmode =>
                mix.HasHardmode(),
            LeaderboardKind.CoOp => PlayerNumberKind.CoOpPasses.IsOn(mix),
            LeaderboardKind.ChartFirsts => PlayerNumberKind.ChartFirsts.IsOn(mix),
            LeaderboardKind.WeeklyCharts or LeaderboardKind.DailyStep => mix.HasWeeklyBoard(),
            _ => mix.HasPumbility()
        };
    }

    private static int TieBreakOf(this LeaderboardKind board, PlayerFigures figures)
    {
        return board == LeaderboardKind.NetScore ? figures.Legacy?.TripleS ?? 0 : 0;
    }
}

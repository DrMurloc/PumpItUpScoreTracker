using ScoreTracker.Domain.Services;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Domain;

internal static class LeaderboardKinds
{
    public static IReadOnlyList<LeaderboardKind> On(MixEnum mix)
    {
        return Enum.GetValues<LeaderboardKind>().Where(board => board.IsOn(mix)).ToArray();
    }

    public static double FigureOf(this LeaderboardKind board, PlayerFigures figures)
    {
        return board switch
        {
            LeaderboardKind.Pumbility => figures.Pumbility,
            LeaderboardKind.SinglesPumbility => figures.SinglesPumbility,
            LeaderboardKind.DoublesPumbility => figures.DoublesPumbility,
            LeaderboardKind.Completion => figures.Completion,
            LeaderboardKind.NetScore => figures.Legacy?.NetScore ?? 0,
            _ => throw new ArgumentOutOfRangeException(nameof(board), board, null)
        };
    }

    public static IReadOnlyList<LeaderboardRow> Rank(this LeaderboardKind board, IEnumerable<SeenPlayer> players)
    {
        var listed = players.Where(p => board.FigureOf(p.Figures) > 0).OrderBy(p => p.User.Name);
        return Placements.Olympic(listed, p => (board.FigureOf(p.Figures), board.TieBreakOf(p.Figures)))
            .Select(p => new LeaderboardRow(p.Place, p.Item.User, p.Item.Seen, board.FigureOf(p.Item.Figures),
                p.Item.Figures))
            .ToArray();
    }

    private static bool IsOn(this LeaderboardKind board, MixEnum mix)
    {
        return board == LeaderboardKind.NetScore ? mix.UsesLegacyScoring() : mix.HasPumbility();
    }

    private static int TieBreakOf(this LeaderboardKind board, PlayerFigures figures)
    {
        return board == LeaderboardKind.NetScore ? figures.Legacy?.TripleS ?? 0 : 0;
    }
}

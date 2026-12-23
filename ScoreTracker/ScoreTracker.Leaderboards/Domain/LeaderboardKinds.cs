using ScoreTracker.Domain.Services;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Domain;

internal static class LeaderboardKinds
{
    private static readonly LeaderboardKind[] Numbers =
    {
        LeaderboardKind.ArrowsPressed, LeaderboardKind.TimePlayed, LeaderboardKind.Plays, LeaderboardKind.DaysPlayed,
        LeaderboardKind.Perfects, LeaderboardKind.LongestStreak, LeaderboardKind.PerfectGames,
        LeaderboardKind.ChartsPassed, LeaderboardKind.FullCombos, LeaderboardKind.Bads, LeaderboardKind.Misses,
        LeaderboardKind.RoughGames, LeaderboardKind.StageBreaks, LeaderboardKind.MostTries
    };

    private static readonly LeaderboardKind[] PoolsOfABoard =
    {
        LeaderboardKind.SinglesPumbility, LeaderboardKind.DoublesPumbility, LeaderboardKind.SinglesHardmode,
        LeaderboardKind.DoublesHardmode
    };

    public static IReadOnlyList<LeaderboardKind> On(MixEnum mix, MixStandings standings)
    {
        return Enum.GetValues<LeaderboardKind>().Except(Numbers)
            .Where(board => board.IsOn(mix))
            .Where(board => board != LeaderboardKind.ChartFirsts ||
                            standings.Players.Any(p => board.FigureOf(p.Figures) > 0))
            .ToArray();
    }

    public static IReadOnlyList<LeaderboardKind> WithoutPoolsOn(MixEnum mix, MixStandings standings)
    {
        return On(mix, standings).Except(PoolsOfABoard).ToArray();
    }

    public static IReadOnlyList<LeaderboardKind> NumbersOn(MixEnum mix)
    {
        return Numbers.Where(number => number.IsOn(mix)).ToArray();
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
            _ => figures.Numbers is { } numbers ? board.NumberOf(figures, numbers) : 0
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
            LeaderboardKind.FullCombos => PlayerNumberKind.FullCombos.IsOn(mix),
            LeaderboardKind.ChartsPassed => mix.HasPumbility() && !PlayerNumberKind.FullCombos.IsOn(mix),
            LeaderboardKind.Misses => PlayerNumberKind.Misses.IsOn(mix),
            LeaderboardKind.RoughGames => PlayerNumberKind.RoughGames.IsOn(mix),
            LeaderboardKind.StageBreaks => PlayerNumberKind.StageBreaks.IsOn(mix),
            _ => mix.HasPumbility()
        };
    }

    private static double NumberOf(this LeaderboardKind board, PlayerFigures figures, NumberFigures numbers)
    {
        return board switch
        {
            LeaderboardKind.ArrowsPressed => numbers.ArrowsPressed,
            LeaderboardKind.TimePlayed => numbers.TimePlayed.TotalSeconds,
            LeaderboardKind.Plays => numbers.Plays,
            LeaderboardKind.DaysPlayed => numbers.DaysPlayed,
            LeaderboardKind.Perfects => numbers.Perfects,
            LeaderboardKind.LongestStreak => numbers.LongestStreak,
            LeaderboardKind.PerfectGames => numbers.PerfectGames,
            LeaderboardKind.ChartsPassed => figures.ChartsPassed,
            LeaderboardKind.FullCombos => numbers.FullCombos,
            LeaderboardKind.Bads => numbers.Bads,
            LeaderboardKind.Misses => numbers.Misses,
            LeaderboardKind.RoughGames => numbers.RoughGames,
            LeaderboardKind.StageBreaks => numbers.StageBreaks,
            LeaderboardKind.MostTries => numbers.MostTries,
            _ => throw new ArgumentOutOfRangeException(nameof(board), board, null)
        };
    }

    private static int TieBreakOf(this LeaderboardKind board, PlayerFigures figures)
    {
        return board == LeaderboardKind.NetScore ? figures.Legacy?.TripleS ?? 0 : 0;
    }
}

using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class TheirCoOps
{
    private const int CoOpsToTell = 5;

    public static CoOpSlide? Of(TheirYear year)
    {
        var passed = year.Phoenix2.PassedCharts.Values.Select(chart => chart.Chart).Where(IsACoOp).ToArray();
        var rung = RungOf(year.Year.Player);
        return rung != null || passed.Length >= CoOpsToTell
            ? new CoOpSlide(ByPlayers(passed)) { Rung = rung, Rating = year.Year.Player.Ratings?.CoOpRating }
            : null;
    }

    public static int? RungOf(RecapPlayer player)
    {
        return CoOpLadder.Rungs.Select((rung, i) => (rung.Title, Number: (int?)(i + 1)))
            .Where(rung => player.Titles.Any(title => title == rung.Title)).Max(rung => rung.Number);
    }

    public static IReadOnlyDictionary<int, int> ByPlayers(IEnumerable<Chart> coOps)
    {
        return coOps.CountBy(chart => chart.PlayerCount).OrderBy(players => players.Key)
            .ToDictionary(players => players.Key, players => players.Value);
    }

    public static bool IsACoOp(Chart chart)
    {
        return chart.Type == ChartType.CoOp;
    }
}

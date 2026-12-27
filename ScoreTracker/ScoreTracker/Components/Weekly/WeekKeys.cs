using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.WeeklyChallenge.Contracts;

namespace ScoreTracker.Web.Components.Weekly;

public static class WeekKeys
{
    public static IReadOnlyDictionary<string, WeekBoard> ById(IEnumerable<WeekBoard> boards)
    {
        var named = new Dictionary<string, WeekBoard>(StringComparer.OrdinalIgnoreCase);
        foreach (var board in boards)
        {
            var (id, twin) = (IdOf(board.Chart), 1);
            while (!named.TryAdd(twin == 1 ? id : $"{id}-{twin}", board)) twin++;
        }

        return named;
    }

    public static string? OpenOf(IReadOnlyDictionary<string, WeekBoard> boards, string? asked, Guid? opensOn)
    {
        return boards.Keys.FirstOrDefault(id => id.Equals(asked, StringComparison.OrdinalIgnoreCase))
            ?? boards.Where(board => board.Value.Chart.Id == opensOn).Select(board => board.Key).FirstOrDefault();
    }

    private static string IdOf(Chart chart)
    {
        return chart.Type == ChartType.CoOp ? $"coop{chart.PlayerCount}" : chart.DifficultyString.ToLowerInvariant();
    }
}

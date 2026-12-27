using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.WeeklyChallenge.Contracts;

namespace ScoreTracker.Web.Components.Weekly;

public static class WeekKeys
{
    public const string Daily = "daily";

    public static IReadOnlyDictionary<string, WeekBoard> ById(WeekView week)
    {
        var named = new Dictionary<string, WeekBoard>(StringComparer.OrdinalIgnoreCase);
        foreach (var board in week.Boards)
        {
            var (id, twin) = (IdOf(board.Chart), 1);
            while (!named.TryAdd(twin == 1 ? id : $"{id}-{twin}", board)) twin++;
        }

        if (week.Daily is { } today) named.Add(Daily, today.Board);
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

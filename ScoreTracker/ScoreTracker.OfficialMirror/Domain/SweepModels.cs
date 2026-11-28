using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.OfficialMirror.Domain;

internal sealed record RatingBoardEntry(string BoardName, string Username, decimal Value, Uri? AvatarUrl = null);

internal sealed record MissingChartSighting(string SongName, string ChartType, int? Level);

internal sealed record OfficialChartBoardResult(int BoardIndex, int BoardsTotal, Chart? Chart,
    string? SkipReason, IReadOnlyList<OfficialChartLeaderboardEntry> Entries,
    MissingChartSighting? Missing = null);

internal sealed record MissingChartRow(int Id, string SongName, string ChartType, int? Level,
    DateTimeOffset FirstIdentified, DateTimeOffset LastIdentified);

internal static class Placements
{
    public static IEnumerable<(T Item, int Place)> Olympic<T>(IEnumerable<T> items, Func<T, decimal> value)
    {
        var place = 1;
        foreach (var group in items.GroupBy(value).OrderByDescending(g => g.Key))
        {
            var groupPlace = place;
            foreach (var item in group)
            {
                yield return (item, groupPlace);
                place++;
            }
        }
    }
}

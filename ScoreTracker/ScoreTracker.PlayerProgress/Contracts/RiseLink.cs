using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.PlayerProgress.Contracts;

public static class RiseLink
{
    public const string SettingKey = "Universal__RiseLinked";

    public static bool? Choice(string? saved)
    {
        return bool.TryParse(saved, out var linked) ? linked : null;
    }

    public static bool IsLinked(bool? choice, IEnumerable<RecordedPhoenixScore> scores,
        IDictionary<Guid, Chart> charts)
    {
        return choice ?? scores.Any(score => charts.TryGetValue(score.ChartId, out var chart) &&
                                             chart.Song.Channel.NeedsRiseLink() &&
                                             ChartTypeCategory.Double.Includes(chart.Type));
    }

    public static bool LeavesOut(Chart chart, bool hasScore)
    {
        return chart.Song.Channel.NeedsRiseLink() && !hasScore;
    }
}

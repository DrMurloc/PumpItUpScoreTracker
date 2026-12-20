using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain;

internal static class VideoSideAssigner
{
    public static IReadOnlyDictionary<Guid, VideoSide> DecideSides(
        IReadOnlyCollection<VideoChart> songChartsOnUrl, int totalChartsOnUrl)
    {
        var none = new Dictionary<Guid, VideoSide>();
        if (songChartsOnUrl.Count != 2 || totalChartsOnUrl != 2) return none;
        var charts = songChartsOnUrl.ToArray();
        if (!charts.All(c => c.Type is ChartType.Single or ChartType.SinglePerformance)) return none;
        if (charts[0].Type != charts[1].Type || charts[0].Level == charts[1].Level) return none;

        var (lower, higher) = charts[0].Level < charts[1].Level
            ? (charts[0], charts[1])
            : (charts[1], charts[0]);
        return new Dictionary<Guid, VideoSide>
        {
            [lower.ChartId] = VideoSide.Left,
            [higher.ChartId] = VideoSide.Right
        };
    }
}

[ExcludeFromCodeCoverage]
internal sealed record VideoChart(Guid ChartId, ChartType Type, int Level);

using ScoreTracker.EventCompetition.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.EventCompetition.Domain;

internal static class MoMLeverMath
{
    public static MoMLevers Levers(IReadOnlyList<MoMSessionChart> charts, TimeSpan window, MixEnum mix)
    {
        if (charts.Count == 0)
            return new MoMLevers(0, 0, 0, PhoenixScore.Min, PhoenixLetterGrade.F, window, TimeSpan.Zero, 0);
        var songTime = SongTime(charts);
        var downtime = songTime >= window ? TimeSpan.Zero : window - songTime;
        var averageScore = PhoenixScore.From((int)Math.Round(charts.Average(c => (double)(int)c.Score)));
        return new MoMLevers(
            charts.Count,
            charts.Average(c => c.BalancedLevel),
            charts.Average(c => (int)c.Chart.Level),
            averageScore,
            averageScore.LetterGradeFor(mix),
            downtime,
            songTime,
            charts.Sum(c => c.SessionScore));
    }

    public static TimeSpan SongTime(IReadOnlyList<MoMSessionChart> charts)
    {
        return TimeSpan.FromTicks(charts.Sum(c => c.Chart.Song.Duration.Ticks));
    }

    public static IReadOnlyList<MoMTimedChart> Timeline(IReadOnlyList<MoMSessionChart> charts, TimeSpan window)
    {
        if (charts.Count == 0) return Array.Empty<MoMTimedChart>();
        var result = new List<MoMTimedChart>(charts.Count);
        if (charts.All(c => c.PlayedAt != null))
        {
            var origin = charts[0].PlayedAt!.Value - charts[0].Chart.Song.Duration;
            foreach (var chart in charts)
            {
                var startsAt = chart.PlayedAt!.Value - chart.Chart.Song.Duration - origin;
                result.Add(Timed(chart, startsAt < TimeSpan.Zero ? TimeSpan.Zero : startsAt));
            }

            return result;
        }

        var songTime = SongTime(charts);
        var downtime = songTime >= window ? TimeSpan.Zero : window - songTime;
        var gap = charts.Count > 1 ? downtime / (charts.Count - 1) : TimeSpan.Zero;
        var cursor = TimeSpan.Zero;
        foreach (var chart in charts)
        {
            result.Add(Timed(chart, cursor));
            cursor += chart.Chart.Song.Duration + gap;
        }

        return result;
    }

    private static MoMTimedChart Timed(MoMSessionChart chart, TimeSpan startsAt)
    {
        var length = chart.Chart.Song.Duration;
        var perSecond = length.TotalSeconds > 0 ? chart.SessionScore / length.TotalSeconds : 0;
        return new MoMTimedChart(chart, startsAt, length, perSecond);
    }
}

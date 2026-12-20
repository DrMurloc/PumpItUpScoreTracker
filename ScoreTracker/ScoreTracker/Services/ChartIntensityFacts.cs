using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services;

public sealed record ChartIntensityFacts(decimal? Nps, double? SustainFraction, double? BurstFraction)
{
    public static ChartIntensityFacts? For(Chart chart, ChartStepAnalysisRecord? analysis)
    {
        if (analysis == null) return null;
        var seconds = chart.Song.Duration.TotalSeconds;

        double? Fraction(decimal? value)
        {
            return value != null && seconds > 0 ? (double)value.Value / seconds : null;
        }

        var burst = analysis.TimeUnderTensionSeconds != null && analysis.SustainTimeSeconds != null
            ? Math.Max(0, analysis.TimeUnderTensionSeconds.Value - analysis.SustainTimeSeconds.Value)
            : (decimal?)null;

        return new ChartIntensityFacts(analysis.Nps, Fraction(analysis.SustainTimeSeconds), Fraction(burst));
    }
}

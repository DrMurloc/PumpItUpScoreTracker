using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Storybook;

public static class SampleGlows
{
    public static readonly GlowingCharts All = new(IdsOf(SampleCharts.See, SampleCharts.Paradoxx, SampleCharts.Stager, SampleCharts.D("Ultimatum", 24)),
        IdsOf(SampleCharts.Cleaner, SampleOpenBoard.Chart, SampleCharts.D("Viyella's Nightmare", 18), SampleCharts.D("Clematis Rapsodia", 16)));

    private static HashSet<Guid> IdsOf(params Chart[] charts) => charts.Select(chart => chart.Id).ToHashSet();
}

using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.SharedKernel.Models;

public sealed record ChartLineage(Guid SongId, IReadOnlyList<Chart> On)
{
    public Guid Id => On[0].Id;

    public Chart? In(MixEnum mix)
    {
        return On.FirstOrDefault(chart => chart.Mix == mix);
    }
}

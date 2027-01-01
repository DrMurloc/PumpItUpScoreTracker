using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.SharedKernel.Models;

public sealed record SongLineage(Guid Id, IReadOnlyList<ChartLineage> Charts)
{
    public Song Song => Charts[0].On[0].Song;

    public SongLineage? WithoutGhosts()
    {
        var charts = Charts.Select(chart => chart with { On = chart.On.Where(on => !on.IsGhost).ToArray() })
            .Where(chart => chart.On.Count > 0).ToArray();
        return charts.Length == 0 ? null : this with { Charts = charts };
    }

    public IReadOnlyList<MixEnum> GetMixes()
    {
        return Charts.SelectMany(chart => chart.On).Select(on => on.Mix).Distinct().OrderBy(mix => mix.DisplayOrder()).ToArray();
    }
}

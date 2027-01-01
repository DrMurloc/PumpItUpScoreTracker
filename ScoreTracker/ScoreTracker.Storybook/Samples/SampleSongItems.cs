using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Storybook;

public static class SampleSongItems
{
    public static readonly IReadOnlyCollection<MixEnum> MixesWithSongs = Enum.GetValues<MixEnum>().Except([MixEnum.Pro, MixEnum.Pro2]).ToHashSet();

    public static SongItem Of(IReadOnlyList<ChartTrail> charts, MixEnum mix, int since, Func<Chart, bool>? fits = null)
    {
        var read = charts.Select(chart => chart.In(chart.Stops.Select(stop => stop.Mix).OrderByDescending(each => each == mix).ThenBy(each => each.IsBesideTheMainLine()).ThenByDescending(each => each.DisplayOrder()).First())).ToArray();
        var isHere = read.Any(chart => chart.Mix == mix);
        var found = read.Where(chart => fits?.Invoke(chart.Chart) ?? !isHere || chart.Mix == mix).ToArray();
        return new SongItem(charts[0].Chart.Song, mix, charts.SelectMany(chart => chart.Stops).Select(stop => stop.Mix).ToHashSet())
        {
            Href = "#", Since = since, Charts = found, Others = read.Except(found).ToArray(), Lit = fits == null ? null : found.SelectMany(chart => chart.Trail!).Select(stop => stop.Mix).ToHashSet()
        };
    }

    public static IReadOnlyList<SongItem> On(MixEnum mix) =>
    [
        Of(SampleTrails.AllOf1948, mix, 2023), Of(SampleTrails.Passacaglia, mix, 2012), Of(SampleTrails.Slam, mix, 2000), Of(SampleTrails.FortyFiveRpm, mix, 2008), Of([SampleTrails.NineteenFiftyS16], mix, 2014), Of([SampleTrails.BeatOfTheWar], mix, 2003)
    ];
}

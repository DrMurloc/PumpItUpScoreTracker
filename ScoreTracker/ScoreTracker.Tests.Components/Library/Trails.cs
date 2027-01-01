using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.Components.Library;

internal static class Trails
{
    public static ChartTrail S(string song, params (MixEnum From, MixEnum To, int Level, LegacySlot? Slot)[] stretches) => Of(song, ChartType.Single, stretches);

    public static ChartTrail Of(string song, ChartType type, params (MixEnum From, MixEnum To, int Level, LegacySlot? Slot)[] stretches)
    {
        var stops = stretches.SelectMany(stretch => Stretch(stretch.From, stretch.To).Select(mix => new TrailStop(mix, stretch.Level) { Slot = stretch.Slot })).ToArray();
        return new ChartTrail(SampleCharts.Odin with { Id = Guid.NewGuid(), Type = type, Level = stops[^1].Level, Mix = stops[^1].Mix, Slot = stops[^1].Slot, Song = SampleCharts.Odin.Song with { Name = song } }, stops);
    }

    public static ChartTrail With(this ChartTrail trail, MixEnum mix, ScoreEntry best) => trail with { Stops = trail.Stops.Select(stop => stop.Mix == mix ? stop with { Best = best } : stop).ToArray() };

    private static IEnumerable<MixEnum> Stretch(MixEnum from, MixEnum to) =>
        from == to ? [from] : Mixes.MainLine.Where(mix => mix.DisplayOrder() >= from.DisplayOrder() && mix.DisplayOrder() <= to.DisplayOrder());
}

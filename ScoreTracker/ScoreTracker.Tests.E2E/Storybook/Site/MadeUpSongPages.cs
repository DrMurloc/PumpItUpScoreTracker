using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Songs;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

internal static class MadeUpSongPages
{
    private static readonly SongIndex Songs;
    private static readonly SongLineage Slam;

    static MadeUpSongPages()
    {
        var song = Guid.NewGuid();
        var catalog = new ChartCatalog(SampleTrails.Slam.Select(each => new ChartLineage(song, each.Stops.OrderBy(stop => stop.Mix.DisplayOrder())
            .Select(stop => each.Chart with { Mix = stop.Mix, Level = stop.Level, Slot = stop.Slot, OriginalMix = each.Stops.MinBy(first => first.Mix.DisplayOrder())!.Mix }).ToArray())).ToArray(), []);
        (Songs, Slam) = (new SongIndex(catalog), catalog.Songs[0]);
    }

    public static IReadOnlyList<ChartTrail> FromTheLastMixesBeforeExceed { get; } =
    [
        Trail("Bee", ChartType.Double, "ANDAMIRO", (MixEnum.Premiere3, 8, null), (MixEnum.Prex3, 9, LegacySlot.Freestyle), (MixEnum.Exceed, 9, null), (MixEnum.Phoenix, 11, null), (MixEnum.Phoenix2, 12, null)),
        Trail("Bee", ChartType.HalfDouble, "ANDAMIRO", (MixEnum.Premiere3, 8, null), (MixEnum.Prex3, 9, null)),
        Trail("Bee", ChartType.Single, "WINDFORCE", (MixEnum.Prex3, 9, LegacySlot.Crazy), (MixEnum.Exceed, 14, null), (MixEnum.Phoenix2, 15, null))
    ];

    public static SongsAtAnAddress Answer(GetSongsAtAddressQuery asked)
    {
        var page = Songs.PageOf(Slam, asked.Mix, []);
        return new SongsAtAnAddress(Songs.Known, page with { Charts = Slam.Charts.Select(chart => new ChartOfASong(chart.ReadOn(asked.Mix), chart.On.Select(on => new ChartOnAMix(on.Mix, on.Level, on.Slot, null)).ToArray())).ToArray() }, []);
    }

    private static ChartTrail Trail(string song, ChartType type, string steps, params (MixEnum Mix, int Level, LegacySlot? Slot)[] on)
    {
        var chart = new Chart(Guid.NewGuid(), on[0].Mix, new Song(song, SongType.Arcade, new Uri("https://piuimages.arroweclip.se/songs/made-up.png"), TimeSpan.FromMinutes(2), "BanYa", null), type, on[^1].Level, on[^1].Mix, steps, 500, on[^1].Slot);
        return new ChartTrail(chart, on.Select(each => new TrailStop(each.Mix, each.Level) { Slot = each.Slot }).ToArray());
    }
}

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

    public static ArtistAtAnAddress<SongArtistPage> Answer(GetSongArtistQuery asked)
    {
        var (here, all) = (Cards(30), Cards(60));
        var way = asked.Way ?? WayToLook.Here;
        return new ArtistAtAnAddress<SongArtistPage>(new SongArtistPage("BanYa", "/Artists/banya", Songs.Known)
        {
            Songs = all.Length, Charts = all.Length, SongsOnTheMix = here.Length, LastOn = asked.InView, Way = way, Ways = [(WayToLook.Here, here.Length), (WayToLook.All, all.Length)],
            Came = [new SongsOfAMix(MixEnum.Exceed, all.Select(song => new SongOfAnArtist(song.Song, true)).ToArray())], Shown = way == WayToLook.All ? all : here,
            Steppers = [new PersonInShort("EXC", "/StepArtists/exc", 9), new PersonInShort("NIMGO", "/StepArtists/nimgo", 7)]
        });
    }

    public static ArtistAtAnAddress<StepArtistPage> Answer(GetStepArtistQuery asked)
    {
        var charts = Cards(3).SelectMany(song => song.Charts).ToArray();
        return new ArtistAtAnAddress<StepArtistPage>(new StepArtistPage("NIMGO", "/StepArtists/nimgo", Songs.Known, charts[0])
        {
            Songs = charts.Length, Charts = charts.Length, Way = WayToLook.Here, Ways = [(WayToLook.Here, charts.Length)],
            MostPlayed = charts.Select(chart => new ChartOfASong(chart, [new ChartOnAMix(asked.InView, chart.Level, null, null)])).ToArray()
        });
    }

    public static PeopleListPage Answer(GetPeopleListQuery asked)
    {
        var people = new[] { "EXC", "NIMGO", "SUNNY" }.Where(name => asked.Text == null || name.Contains(asked.Text, StringComparison.OrdinalIgnoreCase)).Select(name => new PersonInAList(name, $"/StepArtists/{name.ToLowerInvariant()}", 9)).ToArray();
        return new PeopleListPage(people, people.Length, 1, 9);
    }

    private static SongInAList[] Cards(int many)
    {
        return Enumerable.Range(1, many).Select(at => Trail($"Song {at}", ChartType.Single, "EXC", (MixEnum.Exceed, 9, null), (MixEnum.Phoenix2, 9, null)).Chart).Select(chart => new SongInAList(chart.Song, [MixEnum.Exceed, MixEnum.Phoenix2], [chart], [])).ToArray();
    }

    private static ChartTrail Trail(string song, ChartType type, string steps, params (MixEnum Mix, int Level, LegacySlot? Slot)[] on)
    {
        var chart = new Chart(Guid.NewGuid(), on[0].Mix, new Song(song, SongType.Arcade, new Uri("https://piuimages.arroweclip.se/songs/made-up.png"), TimeSpan.FromMinutes(2), "BanYa", null), type, on[^1].Level, on[^1].Mix, steps, 500, on[^1].Slot);
        return new ChartTrail(chart, on.Select(each => new TrailStop(each.Mix, each.Level) { Slot = each.Slot }).ToArray());
    }
}

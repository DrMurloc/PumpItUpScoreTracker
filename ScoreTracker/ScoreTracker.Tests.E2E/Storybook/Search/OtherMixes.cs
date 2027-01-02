using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain.Songs;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services.Search;

namespace ScoreTracker.Tests.E2E.Storybook.Search;

internal static class OtherMixes
{
    private static readonly (MixEnum Mix, int Year)[] Years =
    [
        (MixEnum.Prex3, 2003), (MixEnum.Exceed, 2004), (MixEnum.NxAbsolute, 2008), (MixEnum.Fiesta2, 2012), (MixEnum.Infinity, 2013), (MixEnum.Prime, 2014), (MixEnum.Prime2, 2016), (MixEnum.XX, 2019), (MixEnum.Phoenix, 2023), (MixEnum.Rise, 2025),
        (MixEnum.Phoenix2, 2026)
    ];

    private static readonly Dictionary<string, string> Steppers = new() { ["Gargoyle"] = "WINDFORCE", ["Gargoyle - FULL SONG -"] = "WINDFORCE", ["Slam"] = "NIMGO" };

    public static Elsewhere Beside(MixEnum mix)
    {
        var catalog = CatalogOf(mix);
        return GetElsewhereHandler.From(catalog, new SongIndex(catalog), mix);
    }

    public static MixInAList[] Mixes { get; } = Years.Reverse().Select(mix => new MixInAList(mix.Mix, mix.Year, 100 + mix.Year % 100, 900, 9, [])).ToArray();

    public static SearchFile FileBeside(MixEnum mix)
    {
        return SearchFile.Holding(SearchElsewhere.From(Beside(mix), Mixes, PhoenixTwoSongs.KoreanNames));
    }

    private static ChartCatalog CatalogOf(MixEnum mix)
    {
        var here = PhoenixTwoSongs.ChartsOn(mix).GroupBy(chart => chart.Song.Name).SelectMany(song =>
        {
            var id = Guid.NewGuid();
            return song.Select(chart => new ChartLineage(id, [chart with { StepArtist = Steppers.TryGetValue(song.Key, out var steps) ? steps : null }]));
        });
        ChartLineage[] elsewhere =
        [
            A("Adios", "Everglow", "NIMGO", MixEnum.XX), A("Adios", "Eun Ji Won", "WINDFORCE", MixEnum.NxAbsolute, MixEnum.Fiesta2), A("Adios - FULL SONG -", "Eun Ji Won", "WINDFORCE", MixEnum.NxAbsolute),
            A("Step", "KARA", "NIMGO", MixEnum.Fiesta2, MixEnum.Prime), A("BanYa Hard Mix", "BanYa", "NIMGO", MixEnum.Infinity), A("Hypnosis", "SLAM & BanYa", "LANDO", MixEnum.Exceed),
            A("Love Code", "Somebody Else", "LANDO", MixEnum.Rise), A("LOVE SCENARIO", "iKON", "NIMGO", MixEnum.XX), A("Love Eternal", "Somebody Else", "NIMGO", MixEnum.Infinity), A("Endless Love", "KARA", "NIMGO", MixEnum.Prime)
        ];
        return new ChartCatalog(here.Concat(elsewhere.Where(chart => chart.In(mix) == null)).ToArray(), Years.Select(each => new VersionStamp(each.Mix, "1.00.0", new DateOnly(each.Year, 1, 1), 10)));
    }

    private static ChartLineage A(string name, string artist, string steps, params MixEnum[] on)
    {
        var id = Guid.NewGuid();
        var song = new Song(name, SongType.Arcade, new Uri($"https://piuimages.arroweclip.se/songs/{string.Concat(name.Where(char.IsLetterOrDigit))}.png"), TimeSpan.FromMinutes(2), artist, null);
        return new ChartLineage(Guid.NewGuid(), on.Select(mix => new Chart(id, on[0], song, ChartType.Single, 12, mix, steps, null)).ToArray());
    }
}

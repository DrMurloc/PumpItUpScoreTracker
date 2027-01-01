using System;
using System.Linq;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;

namespace ScoreTracker.Tests.DomainTests;

public sealed class SongAddressTests
{
    [Fact]
    [Trait("Verifies", "SONGPAGE-002")]
    public void ASongsAddressIsItsNameTheWayAChartsAddressWritesIt()
    {
        var catalog = new ChartCatalog([..ASong("Good Night", "Dreamcatcher", 1, Prime2), ..ASong("!", "Onyx", 1, Infinity), ..ASong("다시 만난 세계", "SNSD", 1, Phoenix)], []);

        Assert.Equal(["/Songs/good-night", "/Songs/exclamation", "/Songs/다시-만난-세계"], catalog.Songs.Select(song => song.Song.PagePath()));
        Assert.Equal("Good Night", catalog.SongsAt("GOOD-Night").Single().Song.Name);
        Assert.Empty(catalog.SongsAt("no-such-song"));
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-002")]
    public void TwoOfOneNameHaveTheirArtistBehindItThenTheMixTheyCameOutOnThenANumber()
    {
        var catalog = new ChartCatalog(
        [
            ..ASong("Step", "KARA", 2, Fiesta2, Prime), ..ASong("STEP", "SID-Sound", 1, Prime2, Phoenix2),
            ..ASong("Baroque Virus - FULL SONG -", "Zircon", 1, XX, Phoenix), ..ASong("Baroque Virus - FULL SONG -", "Zircon", 1, Infinity),
            ..ASong("PICK ME", "PRODUCE 101", 2, Prime2, XX), ..ASong("PICK ME", "PRODUCE 101", 3, Prime2)
        ], []);

        Assert.Equal(
        [
            "/Songs/step-kara", "/Songs/step-sid-sound", "/Songs/baroque-virus-full-song-zircon-xx", "/Songs/baroque-virus-full-song-zircon-infinity",
            "/Songs/pick-me-produce-101-prime-2-2", "/Songs/pick-me-produce-101-prime-2"
        ], catalog.Songs.Select(song => song.Song.PagePath()));
        Assert.Equal(["KARA", "SID-Sound"], catalog.SongsAt("step").Select(song => song.Song.Artist.ToString()));
        Assert.All(catalog.Songs, song => Assert.Same(song, catalog.SongsAt(song.Song.PagePath()["/Songs/".Length..]).Single()));
        Assert.All(catalog.Charts.SelectMany(chart => chart.On), chart => Assert.NotNull(chart.Song.Address));
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-002")]
    public void AnAddressSomebodyElseHasByNameIsNeverGivenTwice()
    {
        var catalog = new ChartCatalog([..ASong("Step", "KARA", 1, Prime), ..ASong("Step", "SID-Sound", 1, Prime2), ..ASong("Step KARA", "Somebody", 1, XX)], []);

        Assert.Equal(["/Songs/step-kara-2", "/Songs/step-sid-sound", "/Songs/step-kara"], catalog.Songs.Select(song => song.Song.PagePath()));
    }

    [Fact]
    [Trait("Verifies", "GHOST-002")]
    public void ASongThatIsOnlyAGhostHasNoAddressAndTakesNobodys()
    {
        var ghost = new ChartBuilder().WithSongName("Step").WithArtist("Nobody").WithMix(Phoenix2).AsGhost().Build();
        var catalog = new ChartCatalog([..ASong("Step", "KARA", 1, Prime), new ChartLineage(Guid.NewGuid(), [ghost])], []);

        Assert.Equal("/Songs/step", catalog.Songs[0].Song.PagePath());
        Assert.Equal("KARA", catalog.SongsAt("step").Single().Song.Artist);
    }

    private static ChartLineage[] ASong(string name, string artist, int charts, params MixEnum[] mixes)
    {
        var song = Guid.NewGuid();
        return Enumerable.Range(1, charts).Select(level => (Id: Guid.NewGuid(), Level: level)).Select(chart => new ChartLineage(song, mixes
            .Select(mix => new ChartBuilder().WithId(chart.Id).WithSongName(name).WithArtist(artist).WithOriginalMix(mixes[0]).WithMix(mix).WithLevel(chart.Level).Build()).ToArray())).ToArray();
    }
}

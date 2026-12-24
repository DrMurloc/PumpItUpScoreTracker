using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.E2E.Storybook.Search;
using ScoreTracker.Web.Services.Search;
using Xunit;

namespace ScoreTracker.Tests.Components.Search;

public sealed class SearchSongTests
{
    private static readonly IReadOnlyDictionary<Name, Name> NoKoreanNames = new Dictionary<Name, Name>();

    private static Chart Chart(MixEnum mix, ChartType type, int level, LegacySlot? slot = null, string song = "Gargoyle")
    {
        return ChartSlugsTests.BuildChart(song: song, mix: mix, type: type, level: level, slot: slot);
    }

    [Fact]
    public void ASongIsOneRowWithEverythingItsRowShows()
    {
        var charts = new[]
        {
            Chart(MixEnum.Phoenix2, ChartType.CoOp, 3), Chart(MixEnum.Phoenix2, ChartType.Double, 14),
            Chart(MixEnum.Phoenix2, ChartType.Single, 22), Chart(MixEnum.Phoenix2, ChartType.Single, 4),
            Chart(MixEnum.Phoenix2, ChartType.Single, 4), Chart(MixEnum.Phoenix2, ChartType.Single, 1, song: "1949")
        };

        var songs = SearchSong.From(charts,
            new Dictionary<Name, Name> { ["Gargoyle"] = "가고일", ["1949"] = "1949" });

        Assert.Equal(new[]
        {
            new SearchSong("1949", null, "msgoon", "https://example.invalid/x.png", "/Charts/phoenix-2/1949", "s1"),
            new SearchSong("Gargoyle", "가고일", "msgoon", "https://example.invalid/x.png", "/Charts/phoenix-2/gargoyle",
                "s4 s22 d14 coop3")
        }, songs);
    }

    [Fact]
    public void AChartIsWrittenTheWayItsMixAddressesIt()
    {
        Assert.Equal("s15 hd22", Assert.Single(SearchSong.From(
            new[] { Chart(MixEnum.Rise, ChartType.HalfDouble, 22), Chart(MixEnum.Rise, ChartType.Single, 15) },
            NoKoreanNames)).Charts);
        Assert.Equal("s6:hard-6 s9:another-hard-9 d7:freestyle-7", Assert.Single(SearchSong.From(
            new[]
            {
                Chart(MixEnum.Extra, ChartType.Double, 7, LegacySlot.Freestyle),
                Chart(MixEnum.Extra, ChartType.Single, 9, LegacySlot.AnotherHard),
                Chart(MixEnum.Extra, ChartType.Single, 6, LegacySlot.Hard)
            }, NoKoreanNames)).Charts);
    }

    [Fact]
    [Trait("Verifies", "GHOST-002")]
    public void AGhostChartIsMarkedUnlessTheSongHasTheSameOneForReal()
    {
        Assert.Equal("~s19 s21 hd22", Assert.Single(SearchSong.From(new[]
        {
            Chart(MixEnum.Rise, ChartType.HalfDouble, 22) with { IsGhost = true }, Chart(MixEnum.Rise, ChartType.HalfDouble, 22),
            Chart(MixEnum.Rise, ChartType.Single, 21), Chart(MixEnum.Rise, ChartType.Single, 19) with { IsGhost = true }
        }, NoKoreanNames)).Charts);
        Assert.Equal("~s6:hard-6", Assert.Single(SearchSong.From(
            new[] { Chart(MixEnum.Extra, ChartType.Single, 6, LegacySlot.Hard) with { IsGhost = true } },
            NoKoreanNames)).Charts);
    }

    [Fact]
    public void AllOfPhoenixTwoIsUnder35KilobytesCompressedAndNoTwoSongsShareAnAddress()
    {
        var songs = SearchSong.From(PhoenixTwoSongs.ChartsOn(MixEnum.Phoenix2), PhoenixTwoSongs.KoreanNames);

        Assert.Equal(686, songs.Select(s => s.To).Distinct().Count());
        using var compressed = new MemoryStream();
        using (var gzip = new GZipStream(compressed, CompressionLevel.Optimal, true))
        {
            gzip.Write(SearchFile.Holding(songs).Content);
        }

        Assert.InRange(compressed.Length, 1, 35 * 1024);
    }
}

using ScoreTracker.Components;
using System;
using System.Collections.Generic;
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
            new Dictionary<Name, Name> { ["Gargoyle"] = "가고일", ["1949"] = "1949" }, GlowingCharts.None);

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
            NoKoreanNames, GlowingCharts.None)).Charts);
        Assert.Equal("s6:hard-6 s9:another-hard-9 d7:freestyle-7", Assert.Single(SearchSong.From(
            new[]
            {
                Chart(MixEnum.Extra, ChartType.Double, 7, LegacySlot.Freestyle),
                Chart(MixEnum.Extra, ChartType.Single, 9, LegacySlot.AnotherHard),
                Chart(MixEnum.Extra, ChartType.Single, 6, LegacySlot.Hard)
            }, NoKoreanNames, GlowingCharts.None)).Charts);
    }

    [Fact]
    [Trait("Verifies", "HMLIST-010")]
    public void AChartThatGlowsSaysSoBehindItsAddress()
    {
        var (rare, held) = (Chart(MixEnum.Phoenix2, ChartType.Single, 22), Chart(MixEnum.Phoenix2, ChartType.Double, 21));

        Assert.Equal("s15 s22:s22:rare d21:d21:held", Assert.Single(SearchSong.From([Chart(MixEnum.Phoenix2, ChartType.Single, 15), rare, held], NoKoreanNames,
            new GlowingCharts(new HashSet<Guid> { rare.Id }, new HashSet<Guid> { held.Id }))).Charts);
    }

    [Fact]
    [Trait("Verifies", "GHOST-002")]
    public void AGhostChartIsMarkedUnlessTheSongHasTheSameOneForReal()
    {
        Assert.Equal("~s19 s21 hd22", Assert.Single(SearchSong.From(new[]
        {
            Chart(MixEnum.Rise, ChartType.HalfDouble, 22) with { IsGhost = true }, Chart(MixEnum.Rise, ChartType.HalfDouble, 22),
            Chart(MixEnum.Rise, ChartType.Single, 21), Chart(MixEnum.Rise, ChartType.Single, 19) with { IsGhost = true }
        }, NoKoreanNames, GlowingCharts.None)).Charts);
        Assert.Equal("~s6:hard-6", Assert.Single(SearchSong.From(
            new[] { Chart(MixEnum.Extra, ChartType.Single, 6, LegacySlot.Hard) with { IsGhost = true } },
            NoKoreanNames, GlowingCharts.None)).Charts);
    }

    [Fact]
    [Trait("Verifies", "CPAGE-001")]
    public void AChartThatLivesElsewhereSaysWhereAndOfTwoAtOneAddressTheOneItOpensIsThere()
    {
        Assert.Equal("s18 s20:s20::phoenix s21:s21::phoenix/s20 d22:d22:held:phoenix d23", Assert.Single(SearchSong.From(
        [
            Chart(MixEnum.Phoenix2, ChartType.Single, 21) with { Home = new ChartHome(MixEnum.Phoenix, 20) },
            Chart(MixEnum.Phoenix2, ChartType.Single, 20) with { Home = new ChartHome(MixEnum.Phoenix, 20) },
            Chart(MixEnum.Phoenix2, ChartType.Single, 18) with { Home = new ChartHome(MixEnum.Phoenix, 18), Id = Guid.Empty },
            Chart(MixEnum.Phoenix2, ChartType.Single, 18) with { Home = new ChartHome(MixEnum.Phoenix2, 18) },
            _held, Chart(MixEnum.Phoenix2, ChartType.Double, 23)
        ], NoKoreanNames, new GlowingCharts(new HashSet<Guid>(), new HashSet<Guid> { _held.Id }))).Charts);
    }

    private static readonly Chart _held = Chart(MixEnum.Phoenix2, ChartType.Double, 22) with { Home = new ChartHome(MixEnum.Phoenix, 22) };

    [Fact]
    public void NoTwoSongsOfPhoenixTwoShareAnAddress()
    {
        var songs = SearchSong.From(PhoenixTwoSongs.ChartsOn(MixEnum.Phoenix2), PhoenixTwoSongs.KoreanNames, GlowingCharts.None);

        Assert.Equal(686, songs.Select(s => s.To).Distinct().Count());
    }
}

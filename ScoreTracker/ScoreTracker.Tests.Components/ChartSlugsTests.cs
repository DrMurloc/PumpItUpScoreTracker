using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ChartSlugsTests
{
    internal static Chart BuildChart(Guid? id = null, string song = "Baroque Virus - FULL SONG",
        MixEnum mix = MixEnum.Phoenix, int level = 20, ChartType type = ChartType.Double,
        LegacySlot? slot = null)
    {
        return new Chart(id ?? Guid.NewGuid(), MixEnum.XX,
            new Song(Name.From(song), SongType.FullSong, new Uri("https://example.invalid/x.png"),
                TimeSpan.FromMinutes(2), Name.From("msgoon"), null),
            type, level, mix, null, null, slot);
    }

    internal static Chart[] WithTheirHomes(params Chart[] charts)
    {
        return charts.Select(chart =>
        {
            var everywhere = charts.Where(other => other.Id == chart.Id).ToDictionary(other => other.Mix);
            var home = everywhere.GetValueOrDefault(MixEnum.Phoenix) ?? everywhere.GetValueOrDefault(chart.OriginalMix);
            return chart with { Home = home == null ? null : new ChartHome(home.Mix, home.Level, home.Slot) };
        }).ToArray();
    }

    [Theory]
    [InlineData("Baroque Virus - FULL SONG", "baroque-virus-full-song")]
    [InlineData("Why Don't You Get Up and Dance, Man?", "why-dont-you-get-up-and-dance-man")]
    [InlineData("다시 만난 세계", "다시-만난-세계")]
    [InlineData("A__B  C", "a-b-c")]
    [InlineData("  Trailing -- Punct!!  ", "trailing-punct")]
    [Trait("Verifies", "CPAGE-002")]
    public void SongSlugsAreLowercaseHyphenatedAndUnicodePreserving(string song, string expected)
    {
        Assert.Equal(expected, ChartSlugs.SlugifySong(Name.From(song)));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, "phoenix")]
    [InlineData(MixEnum.Phoenix2, "phoenix-2")]
    [InlineData(MixEnum.XX, "xx")]
    [InlineData(MixEnum.ThirdObg, "3rd-obg")]
    [Trait("Verifies", "CPAGE-002")]
    public void MixSlugsComeFromTheMixDisplayName(MixEnum mix, string expected)
    {
        Assert.Equal(expected, ChartSlugs.MixSlug(mix));
    }

    [Fact]
    [Trait("Verifies", "CPAGE-002")]
    public void DifficultySlugIsTheLoweredDifficultyString()
    {
        Assert.Equal("d20", ChartSlugs.DifficultySlug(BuildChart()));
        Assert.Equal("s18", ChartSlugs.DifficultySlug(BuildChart(type: ChartType.Single, level: 18)));
    }

    [Fact]
    [Trait("Verifies", "CPAGE-002")]
    public void SlottedChartsSlugTheirSlotBecauseTheShorthandIsAmbiguous()
    {
        Assert.Equal("crazy-6",
            ChartSlugs.DifficultySlug(BuildChart(type: ChartType.Single, level: 6, slot: LegacySlot.Crazy)));
        Assert.Equal("another-hard-9",
            ChartSlugs.DifficultySlug(BuildChart(type: ChartType.Single, level: 9, slot: LegacySlot.AnotherHard)));
    }

    [Fact]
    [Trait("Verifies", "CPAGE-002")]
    public void UnslugifiableNamesFallBackToStableSlugs()
    {
        Assert.Equal("exclamation", ChartSlugs.SlugifySong(Name.From("!")));
        Assert.Equal("untitled", ChartSlugs.SlugifySong(Name.From("?!")));
    }

    [Fact]
    [Trait("Verifies", "CPAGE-001")]
    public void CanonicalPathMountsUnderChartsAndComposesMixSongAndDifficulty()
    {
        Assert.Equal("/Charts/phoenix/baroque-virus-full-song/d20", BuildChart().CanonicalPath());
    }

    [Theory]
    [Trait("Verifies", "CPAGE-001")]
    [InlineData(MixEnum.Phoenix2, 21, null, MixEnum.Phoenix, 20, null, "/Charts/phoenix/baroque-virus-full-song/s20")]
    [InlineData(MixEnum.Prex3, 6, LegacySlot.Hard, MixEnum.Phoenix, 8, null, "/Charts/phoenix/baroque-virus-full-song/s8")]
    [InlineData(MixEnum.Infinity, 9, null, MixEnum.Prex3, 9, LegacySlot.Crazy, "/Charts/the-prex-3/baroque-virus-full-song/crazy-9")]
    public void ALinkSaysTheMixTheLevelAndTheSlotOfTheChartsHome(MixEnum mix, int level, LegacySlot? slot, MixEnum home, int levelThere, LegacySlot? slotThere, string link)
    {
        var chart = BuildChart(mix: mix, level: level, type: ChartType.Single, slot: slot) with { Home = new ChartHome(home, levelThere, slotThere) };

        Assert.Equal(link, chart.CanonicalPath());
    }
}

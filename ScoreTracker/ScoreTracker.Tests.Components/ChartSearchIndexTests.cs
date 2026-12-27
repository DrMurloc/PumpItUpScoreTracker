using System.Collections.Generic;
using System.Linq;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ChartSearchIndexTests
{
    private static readonly Chart GargoyleD22 = ChartSlugsTests.BuildChart(song: "Gargoyle", level: 22);
    private static readonly Chart GargoyleS19 =
        ChartSlugsTests.BuildChart(song: "Gargoyle", level: 19, type: ChartType.Single);
    private static readonly Chart GargoyleFullD22 =
        ChartSlugsTests.BuildChart(song: "Gargoyle - FULL SONG -", level: 22);
    private static readonly Chart RockD22 = ChartSlugsTests.BuildChart(song: "Rock the house", level: 22);

    private static readonly ChartSearchIndex Index =
        ChartSearchIndex.Build(new[] { RockD22, GargoyleFullD22, GargoyleD22, GargoyleS19 });

    private static IEnumerable<Chart> Found(string term)
    {
        return Index.SearchNames(term).Select(name => Index.ByName[name]);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-004")]
    public void ADisplayNameIsSongThenDifficulty()
    {
        Assert.Equal("Gargoyle D22", ChartSearchIndex.NameOf(GargoyleD22));
        Assert.True(Index.TryGet("gargoyle d22", out var chart));
        Assert.Same(GargoyleD22, chart);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-005")]
    public void AnExactSongNameLeadsThenTypeThenLevel()
    {
        Assert.Equal(new[] { GargoyleS19, GargoyleD22, GargoyleFullD22 }, Found("gargoyle"));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-004")]
    public void ATrailingShorthandNarrowsToThatDifficulty()
    {
        Assert.Equal(new[] { GargoyleD22, GargoyleFullD22 }, Found("gargoyle d22"));
        Assert.Equal(new[] { GargoyleS19 }, Found("Gargoyle S19"));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-004")]
    public void AShorthandAloneListsTheFolder()
    {
        Assert.Equal(new[] { GargoyleD22, GargoyleFullD22, RockD22 }, Found(" d22"));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-005")]
    public void AnEmptyTermIsTheCatalogAlphabetical()
    {
        Assert.Equal(new[] { GargoyleS19, GargoyleD22, GargoyleFullD22, RockD22 }, Found(""));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-004")]
    public void NothingMatchingIsEmptyNotAThrow()
    {
        Assert.Empty(Found("zzz"));
        Assert.Empty(ChartSearchIndex.Empty.SearchNames("gargoyle"));
    }
}

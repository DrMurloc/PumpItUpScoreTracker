using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ScoreTracker.Domain.Models.Titles.Interface;
using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class TitleSongNameTests
{
    public static readonly TheoryData<string, string> CorrectedPhoenix2Songs = new()
    {
        { "[TWIST S] LV.7", "Love is a Danger Zone(Cranky Mix)" },
        { "[TWIST S] LV.9", "Love is a Danger Zone pt. 2" },
        { "[TWIST D] LV.9", "Love is a Danger Zone(Cranky Mix)" },
        { "[TWIST D] LV.10", "Love is a Danger Zone pt. 2" },
        { "[SLOW] LV.2", "Twist of Fate (feat. Ruriling)" },
        { "[SLOW] LV.7", "Twist of Fate (feat. Ruriling)" },
        { "[HALF] LV.7", "Utsushiyo No Kaze feat. Kana" },
        { "[BRACKET] LV.4", "Meteo5cience (GADGET mix)" },
        { "[BRACKET] LV.5", "Phalanx \"RS2018 edit\"" },
        { "[BRACKET] LV.6", "Meteo5cience (GADGET mix)" },
        { "[BRACKET] LV.9", "Phalanx \"RS2018 edit\"" },
        { "[ZERO] SINGLE BOSS BREAKER", "Love is a Danger Zone pt. 2" },
        { "[ZERO] DOUBLE BOSS BREAKER", "Love is a Danger Zone pt. 2" },
        { "[FIESTA2] SINGLE BOSS BREAKER", "Ignis Fatuus(DM Ashura Mix)" },
        { "[FIESTA2] DOUBLE BOSS BREAKER", "Ignis Fatuus(DM Ashura Mix)" }
    };

    public static readonly TheoryData<string, string> CorrectedPhoenixSongs = new()
    {
        { "[FIESTA2] Single Boss breaker", "Ignis Fatuus(DM Ashura Mix)" },
        { "[FIESTA2] Double Boss breaker", "Ignis Fatuus(DM Ashura Mix)" }
    };

    [Theory]
    [MemberData(nameof(CorrectedPhoenix2Songs))]
    public void Phoenix2TitlesNameTheirSongTheWayTheCatalogSpellsIt(string titleName, string songName)
    {
        var title = Assert.IsAssignableFrom<ISpecificChartTitle>(Phoenix2TitleList.GetTitleByName(titleName));

        Assert.Equal(songName, (string)title.SongName);
    }

    [Theory]
    [MemberData(nameof(CorrectedPhoenixSongs))]
    public void PhoenixTitlesNameTheirSongTheWayTheCatalogSpellsIt(string titleName, string songName)
    {
        var title = Assert.IsAssignableFrom<ISpecificChartTitle>(PhoenixTitleList.GetTitleByName(titleName));

        Assert.Equal(songName, (string)title.SongName);
    }

    [Fact]
    public void SongsNamedByBothTitleListsAreSpelledIdentically()
    {
        var byShape = ChartTitles()
            .GroupBy(t => Shape(t.SongName), StringComparer.Ordinal)
            .Where(g => g.Select(t => (string)t.SongName).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1)
            .Select(g => string.Join(" / ", g.Select(t => $"\"{t.SongName}\"")
                .Distinct(StringComparer.OrdinalIgnoreCase)))
            .ToArray();

        Assert.True(byShape.Length == 0,
            "The same song is spelled two ways across the title lists — one of them cannot match a " +
            "chart: " + string.Join(" · ", byShape));
    }

    [Fact]
    public void EveryChartTitleNamesANonEmptySong()
    {
        var titles = ChartTitles();

        Assert.NotEmpty(titles);
        Assert.All(titles, t => Assert.False(string.IsNullOrWhiteSpace(t.SongName)));
    }

    private static IReadOnlyList<ISpecificChartTitle> ChartTitles()
    {
        return PhoenixTitleList.BuildList().Concat(Phoenix2TitleList.BuildList())
            .OfType<ISpecificChartTitle>()
            .ToArray();
    }

    private static string Shape(Name songName)
    {
        var builder = new StringBuilder();
        foreach (var c in (string)songName)
            if (char.IsLetterOrDigit(c))
                builder.Append(char.ToLowerInvariant(c));

        return builder.ToString();
    }
}

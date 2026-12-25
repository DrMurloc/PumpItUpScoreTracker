using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class StatTilesTests : ComponentTestBase
{
    [Fact]
    public void ItsNumbersStandUnderTheirNamesAndTheSetIsReadByItsOwn()
    {
        var tiles = Draw(new StatItem("PUMBILITY", "17,737.55") { Note = "#754 in the world" }, new StatItem("Downtime", "29") { Unit = "%", Key = "chart-singles" });
        var set = tiles.Find(".piu-stats");

        Assert.Equal(("group", "Yours", "2"), (set.GetAttribute("role"), set.GetAttribute("aria-label"), set.GetAttribute("data-n")));
        Assert.Equal(["PUMBILITY", "Downtime"], tiles.FindAll(".piu-stat > .piu-eyebrow").Select(name => name.TextContent));
        Assert.Equal("17,737<i>.55</i>", tiles.Find(".value > .n").InnerHtml);
        Assert.Equal("%", tiles.Find(".value > .unit").TextContent);
        Assert.Equal("--key:var(--chart-singles)", tiles.Find(".key").GetAttribute("style"));
        Assert.All(tiles.FindAll(".piu-stat"), tile => Assert.Equal("div", tile.LocalName));
    }

    [Fact]
    public async Task OneGoesSomewhereAnotherFiltersAndTheRestAreOnlyRead()
    {
        var pressed = 0;
        var tiles = Draw(new StatItem("To Do", "14") { Href = "/Charts" }, new StatItem("Singles", "36") { OnPress = () => pressed++, Current = true }, new StatItem("Doubles", "14") { OnPress = () => pressed += 10 });
        var buttons = tiles.FindAll("button.piu-stat");

        Assert.Equal("/Charts", tiles.Find("a.piu-stat").GetAttribute("href"));
        Assert.Equal(["true", "false"], buttons.Select(button => button.GetAttribute("aria-pressed")));
        Assert.Equal(3, tiles.FindAll(".piu-eyebrow > svg").Count);

        await buttons[1].ClickAsync(new MouseEventArgs());
        Assert.Equal(10, pressed);
    }

    [Fact]
    public async Task WhatAPressChangesOnThePageIsDrawnAgain()
    {
        var pool = RenderComponent<ScoreTracker.Storybook.Examples.StatTiles.PressOne>();
        Assert.Equal(["false", "false"], Pressed());

        await pool.FindAll("button.piu-stat")[0].ClickAsync(new MouseEventArgs());
        Assert.Equal(["true", "false"], Pressed());
        await pool.FindAll("button.piu-stat")[1].ClickAsync(new MouseEventArgs());
        Assert.Equal(["false", "true"], Pressed());
        await pool.FindAll("button.piu-stat")[1].ClickAsync(new MouseEventArgs());
        Assert.Equal(["false", "false"], Pressed());
        return;

        IEnumerable<string?> Pressed() => pool.FindAll("button.piu-stat").Select(tile => tile.GetAttribute("aria-pressed"));
    }

    [Fact]
    public void ARivalsNumberStandsBesideYoursWithANameUnderEach()
    {
        var tiles = Draw(new StatItem("Singles level", "21.80") { Other = new StatOther("TWISTR", "26.84") });

        Assert.NotNull(tiles.Find(".piu-stat").GetAttribute("data-two"));
        Assert.Equal(["21.80", "26.84"], tiles.FindAll(".value").Select(value => value.TextContent));
        Assert.Equal(["You", "TWISTR"], tiles.FindAll(".sub").Select(name => name.TextContent));
    }

    [Theory]
    [InlineData(6, 11, "#6 of 11", 11)]
    [InlineData(1, 24, "#1 of 24", 24)]
    [InlineData(754, 3018, "#754 of 3,018", 0)]
    [InlineData(null, 11, "Not on the board", 11)]
    public void WhereItStandsIsWordsAndUpToTwentyFourPlayersADotForEach(int? place, int of, string words, int dots)
    {
        var stand = Draw(new StatItem("Average difficulty", "22.32") { Standing = new Standing(place, of) }).Find(".stand");

        Assert.Equal(words, stand.TextContent);
        Assert.Equal((place == 1, place == null), (stand.HasAttribute("data-first"), stand.HasAttribute("data-off")));
        Assert.Equal((dots, dots > 0 && place != null ? 1 : 0), (stand.QuerySelectorAll(".dots > i").Length, stand.QuerySelectorAll(".dots > .you").Length));
    }

    [Fact]
    public void AFirstCanHaveWordsOfItsOwnAndOneMorePlayerIsMarkedAndSaid()
    {
        var stand = Draw(new StatItem("Charts", "36") { Standing = new Standing(1, 11) { Words = "Most on the board", Against = ("BRACKETS", 5) } }).Find(".stand");

        Assert.Equal("Most on the board, BRACKETS #5", stand.TextContent);
        Assert.Equal(["them", "you"], stand.QuerySelectorAll(".dots > i").Select((dot, at) => (dot.ClassName, at)).Where(dot => dot.ClassName is { Length: > 0 }).Select(dot => dot.ClassName));
        Assert.Equal("you", stand.QuerySelector(".dots")!.LastElementChild!.ClassName);
    }

    [Fact]
    [Trait("Verifies", "LIB-010")]
    public void ANumberThatIsNotKnownIsADashAndItsNoteSaysWhy()
    {
        var tiles = Draw(new StatItem("PUMBILITY", null) { Note = "Needs 50 scores" });

        Assert.Equal(("–", "Needs 50 scores"), (tiles.Find(".n").TextContent, tiles.Find(".sub").TextContent));
        Assert.NotNull(tiles.Find(".piu-stat").GetAttribute("data-blank"));
    }

    [Fact]
    public void AFifthMakesThemAllRowsAndNoneLosesWhatItSaid()
    {
        var tiles = Draw(new StatItem("Charts", "36") { Note = "1:14:22 of songs", Standing = new Standing(1, 11) { Words = "Most on the board" } }, new StatItem("Downtime", "29") { Unit = "%" },
            new StatItem("Singles level", "21.80") { Other = new StatOther("TWISTR", "26.84") }, new StatItem("Charts passed", "1,204") { Href = "/Charts" }, new StatItem("Points", "42,587") { Help = "What the night is worth." });
        var rows = tiles.FindAll(".piu-statrows dd").Select(row => row.TextContent);

        Assert.Empty(tiles.FindAll(".piu-stats"));
        Assert.Equal(["361:14:22 of songsMost on the board", "29%", "21.80TWISTR 26.84", "1,204", "42,587"], rows);
        Assert.Equal("/Charts", tiles.Find("dd a").GetAttribute("href"));
        Assert.Equal("About Points", tiles.Find("dt .piu-help-mark").GetAttribute("aria-label"));
        Assert.Equal(("group", "Yours"), (tiles.Find(".piu-statrows").GetAttribute("role"), tiles.Find(".piu-statrows").GetAttribute("aria-label")));
    }

    [Theory]
    [InlineData("4", "--em:1.50;--lines:3")]
    [InlineData("21.80", "--em:2.23;--lines:3")]
    [InlineData("17,737.55", "--em:3.96;--lines:3")]
    [InlineData("#754", "--em:2.20;--lines:3")]
    public void TheirNumbersShareTheSizeTheWidestOneFitsIn(string widest, string size)
    {
        Assert.Equal(size, Draw(new StatItem("A", "4"), new StatItem("B", widest) { Note = "Two lines" }).Find(".piu-stats").GetAttribute("style"));
    }

    [Fact]
    public void ANumberBesideAnotherOrWithAUnitNeedsRoomForBoth()
    {
        Assert.Equal("--em:5.46;--lines:3", Draw(new StatItem("Singles level", "21.80") { Other = new StatOther("TWISTR", "26.84") }).Find(".piu-stats").GetAttribute("style"));
        Assert.Equal("--em:1.63;--lines:2", Draw(new StatItem("Downtime", "29") { Unit = "%" }).Find(".piu-stats").GetAttribute("style"));
    }

    [Fact]
    public void ItsPictureStandsInPlaceOfTheNumber()
    {
        var tiles = Draw(new StatItem("Average grade", "S") { Picture = builder => builder.AddMarkupContent(0, "<img alt=\"S\">"), Under = builder => builder.AddMarkupContent(0, "<b>bar</b>") });

        Assert.Equal(("", "S"), (tiles.Find(".n").TextContent, tiles.Find(".n > img").GetAttribute("alt")));
        Assert.Equal("bar", tiles.Find(".piu-stats[data-under] > .piu-stat > .under").TextContent);
    }

    [Fact]
    public void AChangeStandsBesideItsNumberAndBesideAPlaceItCountsPlaces()
    {
        var tiles = Draw(new StatItem("PUMBILITY", "17,738") { Change = 512.4 }, new StatItem("World", $"#{754}") { Change = 55 }, new StatItem("Charts", "36"));

        Assert.Equal(["+512", "55"], tiles.FindAll(".value > .piu-delta").Select(change => change.TextContent));
        Assert.Equal([null, "Up 55 places"], tiles.FindAll(".value > .piu-delta").Select(change => change.GetAttribute("aria-label")));
    }

    [Fact]
    public void AGradesPictureLeansByTheRoomItsFileLeavesBeforeTheLetter()
    {
        var tiles = Draw(new StatItem("Average grade", "S") { Picture = Grade("S") }, new StatItem("Best grade", "SSS") { Picture = Grade("SSS") });

        Assert.Equal(["--lean:0.22", "--lean:0"], tiles.FindAll(".value").Select(value => value.GetAttribute("style")));
        Assert.Equal(["S", "SSS"], tiles.FindAll(".value > .n > img.piu-art").Select(picture => picture.GetAttribute("alt")));
    }

    private IRenderedComponent<StatTiles> Draw(params StatItem[] items) => RenderComponent<StatTiles>(p => p.Add(x => x.Label, "Yours").Add(x => x.Items, items));

    private static RenderFragment Grade(string name) => builder =>
    {
        builder.OpenComponent<GameArt>(0);
        builder.AddComponentParameter(1, nameof(GameArt.Art), ArtKind.Grade);
        builder.AddComponentParameter(2, nameof(GameArt.Name), name);
        builder.AddComponentParameter(3, nameof(GameArt.Mix), MixEnum.Phoenix2);
        builder.CloseComponent();
    };
}

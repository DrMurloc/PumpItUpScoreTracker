using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;

namespace ScoreTracker.Tests.Components.Library;

public sealed class SongCardTests : ComponentTestBase
{
    private static readonly SongItem Asked = SampleSongItems.Of(SampleTrails.AllOf1948, Phoenix2, 2023, chart => chart is { Type: ChartType.Single } && (int)chart.Level is >= 20 and <= 24);

    public SongCardTests()
    {
        this.RenderStatic();
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-003")]
    public void WhatFitsIsABubbleWithALineForWhatItIsToYouAndTheOthersAreOneQuietLine()
    {
        var card = Draw(Asked);

        Assert.Equal(["1948, Single 21, Passed", "1948, Single 24"], card.FindAll(".ball > .piu-hide").Select(ball => ball.TextContent));
        Assert.Equal(["passed", null], card.FindAll(".ball").Select(ball => ball.GetAttribute("data-state")));
        Assert.Equal(["S 18 26", "D 24 27 29", "HD 24 26 28"], card.FindAll(".others > span").Select(kind => kind.TextContent));
        Assert.Empty(card.FindAll(".others > em"));
        Assert.Equal("/Charts/phoenix-2/1948/s21", card.Find(".ball").GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-003")]
    public void WithNothingAskedOverSeveralMixesTheOthersSayWhereTheyAreNot()
    {
        var card = Draw(SampleSongItems.Of(SampleTrails.AllOf1948, Phoenix2, 2023));

        Assert.Equal(7, card.FindAll(".ball").Count);
        Assert.Equal("Not on Phoenix 2:", card.Find(".others > em").TextContent);
        Assert.Equal(["HD 24 26 28"], card.FindAll(".others > span").Select(kind => kind.TextContent));
        Assert.Equal(["Phoenix, 2023", "on Phoenix 2"], card.FindAll(".life > p > *").Select(words => words.TextContent));
    }

    [Fact]
    public async Task APressOnOneOfItsChartsHandsThePageThatChart()
    {
        Chart? opened = null;
        var songs = RenderComponent<SongList>(p => p.Add(l => l.Items, [Asked]).Add(l => l.WithSongs, SampleSongItems.MixesWithSongs).Add(l => l.OnOpen, EventCallback.Factory.Create<Chart>(this, chart => opened = chart)));

        await songs.FindAll("button.ball")[1].ClickAsync(new MouseEventArgs());

        Assert.Equal(Asked.Charts[1].Chart, opened);
    }

    [Theory]
    [Trait("Verifies", "MIXKIT-003")]
    [InlineData("Passed", ChartState.PassedElsewhere, ChartState.Passed)]
    [InlineData("In your top 50", ChartState.Passed, ChartState.Top50)]
    [InlineData("To Do", ChartState.Top50, ChartState.ToDo)]
    public void TheLineSaysFirstWhatABorderWould(string words, params ChartState[] yours)
    {
        var item = Asked with { Charts = [Asked.Charts[0] with { Yours = yours }] };
        var border = RenderComponent<ChartCard>(p => p.Add(c => c.Item, item.Charts[0])).Find(".piu-chart").GetAttribute("data-state");

        var ball = Draw(item).Find(".ball");

        Assert.Equal(border, ball.GetAttribute("data-state"));
        Assert.EndsWith($", {words}", ball.QuerySelector(".piu-hide")!.TextContent);
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-003")]
    public void ASongThatIsGoneHasItsMixesFilledAndSaysUntilWhen()
    {
        var card = Draw(SampleSongItems.Of(SampleTrails.FortyFiveRpm, Phoenix2, 2008));

        Assert.Equal((4, 0, 27), (MarksIn(card, "on"), MarksIn(card, "now"), MarksIn(card, "off")));
        Assert.Equal("On 4 mixes: NXA, Fiesta, Fiesta EX, Fiesta 2", card.Find(".piu-mixstrip").GetAttribute("aria-label"));
        Assert.Equal(["NXA, 2008", "until Fiesta 2"], card.FindAll(".life > p > *").Select(words => words.TextContent));
        Assert.Equal("Remix", card.Find(".pic > i").TextContent);
    }

    [Theory]
    [Trait("Verifies", "MIXKIT-003")]
    [InlineData("new on Phoenix 2", Phoenix2)]
    [InlineData("on Phoenix 2", Phoenix, Phoenix2)]
    [InlineData("until Prime", Fiesta2, Prime, Infinity)]
    [InlineData("only on Infinity", Infinity)]
    [InlineData("only on Rise Arcade and Rise", Rise, RiseArcade)]
    public void UnderTheStripStandsWhatBecameOfIt(string words, params MixEnum[] mixes)
    {
        var card = Draw(new SongItem(SampleCharts.Odin.Song, Phoenix2, mixes));

        Assert.Equal(words, card.Find(".life b").TextContent);
        Assert.Equal((mixes.Contains(Phoenix2) ? 1 : 0, mixes.Length), (MarksIn(card, "now"), MarksIn(card, "on") + MarksIn(card, "now")));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-003")]
    public void OnceSomethingIsAskedTheStripLightsTheMixesOfWhatFits()
    {
        var card = Draw(Asked with { Lit = [Phoenix, Phoenix2] });

        Assert.Equal((1, 1, 2), (MarksIn(card, "on"), MarksIn(card, "now"), MarksIn(card, "was")));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-003")]
    public void EighteenBubblesAreTheMostAndThenItSaysHowManyMoreThereAre()
    {
        var charts = Enumerable.Range(1, 26).Select(level => new ChartItem(SampleCharts.Odin with { Id = Guid.NewGuid(), Level = level }, Phoenix2)).ToArray();

        var card = Draw(Asked with { Charts = charts, Others = [] });

        Assert.Equal((18, "+8"), (card.FindAll(".ball").Count, card.Find(".rest").TextContent));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-003")]
    public void LengthAndBpmAreInTheTableAloneWithADashForWhatNobodyKnows()
    {
        var songs = SampleSongItems.On(Phoenix2);
        IRenderedComponent<SongList> In(UiDensity density) => RenderComponent<SongList>(p => p.Add(l => l.Items, songs).Add(l => l.WithSongs, SampleSongItems.MixesWithSongs).Add(l => l.Density, density));

        Assert.Equal(["BPM 123", "Length –", "Charts 3"], In(UiDensity.Table).FindAll(".piu-songrow")[3].QuerySelectorAll(".n").Select(number => number.TextContent));
        Assert.Equal(["BPM 140 to 202", "Length 1:33", "Charts 1"], In(UiDensity.Table).FindAll(".piu-songrow")[5].QuerySelectorAll(".n").Select(number => number.TextContent));
        foreach (var density in new[] { UiDensity.Comfortable, UiDensity.Compact })
        {
            Assert.DoesNotContain("140 to", In(density).Markup, StringComparison.Ordinal);
            Assert.DoesNotContain("1:33", In(density).Markup, StringComparison.Ordinal);
        }

        Assert.Equal((6, 6, 6), (In(UiDensity.Comfortable).FindAll(".piu-songcard").Count, In(UiDensity.Compact).FindAll(".piu-songtile").Count, In(UiDensity.Table).FindAll(".piu-songrow").Count));
    }

    [Fact]
    public void TheTableCountsEveryChartOfASongUntilSomethingIsAskedAndThenWhatFits()
    {
        string Count(SongItem item) => RenderComponent<SongCard>(p => p.Add(c => c.Item, item).Add(c => c.WithSongs, SampleSongItems.MixesWithSongs).Add(c => c.Density, UiDensity.Table)).FindAll(".n")[^1].TextContent;

        Assert.Equal("Charts 10", Count(SampleSongItems.Of(SampleTrails.AllOf1948, Phoenix2, 2023)));
        Assert.Equal("Charts 2", Count(Asked));
    }

    [Fact]
    public void AnArtistNobodyKnowsIsSaidAndOnesWithPagesCanBeLinks()
    {
        var nobody = Draw(Asked with { Song = Asked.Song with { Artist = "Unknown" } });
        var linked = RenderComponent<SongCard>(p => p.Add(c => c.Item, Asked).Add(c => c.WithSongs, SampleSongItems.MixesWithSongs).Add(c => c.By, "<a href=\"/Artists/slam\">SLAM</a>"));

        Assert.Equal("Artist unknown", nobody.Find(".by").TextContent);
        Assert.Equal("/Artists/slam", linked.Find(".by a").GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-005")]
    public void ALevelFromBeforeExceedWithoutANameIsALabelWithItsType()
    {
        var card = Draw(SampleSongItems.Of([SampleTrails.BeatOfTheWar], Phoenix2, 2003));

        Assert.Equal("Half-Double9", card.Find(".ball > .piu-bubble[data-slot=neutral]").TextContent);
        Assert.Empty(card.FindAll(".ball > img"));
    }

    private IRenderedComponent<SongCard> Draw(SongItem item) => RenderComponent<SongCard>(p => p.Add(c => c.Item, item).Add(c => c.WithSongs, SampleSongItems.MixesWithSongs));

    private static int MarksIn(IRenderedFragment card, string kind) => card.Find($".piu-mixstrip > .{kind}").GetAttribute("d")!.Count(letter => letter == 'M');
}

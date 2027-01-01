using Bunit;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class DrawnChartTests : ComponentTestBase
{
    private const string Heard = "Good Night, Single 20";

    [Fact]
    [Trait("Verifies", "GAMELIB-036")]
    public void APictureHasItsBubbleAndItsNameAndNoPlace()
    {
        var card = Draw(p => p.Add(c => c.Number, 3));

        Assert.Equal(SampleDraw.GoodNight.CanonicalPath(), card.Find("a.piu-tile").GetAttribute("href"));
        Assert.Equal("Good Night", card.Find(".called > .song").TextContent);
        Assert.Equal(("Good Night", Heard), (card.Find(".piu-tile").GetAttribute("data-tip"), Aloud(card)));
        Assert.DoesNotContain("3", card.Find("li").TextContent);
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-036")]
    [InlineData(UiDensity.Compact)]
    [InlineData(UiDensity.Comfortable)]
    public void ThereAreTwoLooksAndNoThird(UiDensity density)
    {
        Assert.Equal("tile", Draw(p => p.Add(c => c.Density, density)).Find("li").GetAttribute("data-look"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-036")]
    public void ARowHasItsPlaceItsBubbleItsJacketAndItsName()
    {
        var row = Draw(p => p.Add(c => c.Density, UiDensity.Table).Add(c => c.Number, 3).Add(c => c.Note, "196 BPM"));

        Assert.Equal("3", row.Find(".piu-chartrow > .number").TextContent);
        Assert.Equal(Heard, row.Find(".name").TextContent);
        Assert.Equal("196 BPM", row.Find(".note").TextContent);
        Assert.Equal("none", row.Find(".piu-chartrow").GetAttribute("role"));
        Assert.Empty(row.FindAll(".called, .end"));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-033")]
    [InlineData(ChartFate.Protected, UiDensity.Compact, "Protected")]
    [InlineData(ChartFate.Vetoed, UiDensity.Compact, "Vetoed")]
    [InlineData(ChartFate.Protected, UiDensity.Table, "Protected")]
    [InlineData(ChartFate.Vetoed, UiDensity.Table, "Vetoed")]
    public void ASignSaysWhatBecameOfItAndTheWordIsOnlyHeard(ChartFate fate, UiDensity density, string word)
    {
        var card = Draw(p => p.Add(c => c.Fate, fate).Add(c => c.Density, density));

        Assert.Equal($"{Heard}, {word}", Aloud(card));
        Assert.Equal(("true", ""), (card.Find(".fate").GetAttribute("aria-hidden"), card.Find(".fate").TextContent));
        Assert.Empty(Draw(p => p.Add(c => c.Density, density)).FindAll(".fate"));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-033")]
    [InlineData(UiDensity.Compact, ".piu-tile")]
    [InlineData(UiDensity.Table, ".name")]
    public async Task WhereAPressMarksTheChartItIsOneButtonAndNoLink(UiDensity density, string all)
    {
        var pressed = 0;
        var card = Draw(p => p.Add(c => c.Density, density).Add(c => c.OnPress, () => pressed++));

        await card.Find($"button{all}").ClickAsync(new MouseEventArgs());

        Assert.Equal(1, pressed);
        Assert.Empty(card.FindAll("a"));
        Assert.False(card.Find("button").HasAttribute("aria-pressed"));
    }

    [Theory]
    [InlineData(UiDensity.Compact, ".piu-tile")]
    [InlineData(UiDensity.Table, ".name")]
    public async Task APageCanShowTheDetailsItself(UiDensity density, string all)
    {
        var opened = new List<Guid>();
        var card = Draw(p => p.Add(c => c.Density, density).Add(c => c.OnOpen, chart => opened.Add(chart.Id)));

        await card.Find($"button{all}").ClickAsync(new MouseEventArgs());

        Assert.Equal([SampleDraw.GoodNight.Id], opened);
        Assert.Empty(card.FindAll("a"));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-034")]
    [InlineData(CardStay.Kept, "Kept")]
    [InlineData(CardStay.Picked, "Picked")]
    public void OneThatStaysHasAPinAndInARowTheWordForIt(CardStay stays, string word)
    {
        var (card, row) = (Draw(p => p.Add(c => c.Stays, stays)), Draw(p => p.Add(c => c.Stays, stays).Add(c => c.Density, UiDensity.Table)));

        Assert.Single(card.FindAll(".called > .piu-icon"));
        Assert.Equal("Good Night", card.Find(".called").TextContent);
        Assert.Equal(word, row.Find(".end > .piu-tag").TextContent);
        Assert.Equal([$"{Heard}, {word}", $"{Heard}, {word}"], [Aloud(card), Aloud(row)]);
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-034")]
    public void OneThatNoLongerFitsHasSteppedBack()
    {
        Assert.True(Draw(p => p.Add(c => c.SteppedBack, true)).Find("li").HasAttribute("data-stepped"));
        Assert.False(Draw().Find("li").HasAttribute("data-stepped"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-034")]
    public async Task APlaceStillToComeLiesFaceDownAndSaysItsNumber()
    {
        var turned = 0;
        var down = RenderComponent<DrawnChart>(p => p.Add(c => c.Mix, MixEnum.Phoenix2).Add(c => c.Number, 3).Add(c => c.OnPress, () => turned++));

        await down.Find("button").ClickAsync(new MouseEventArgs());

        Assert.Equal((1, "Number 3, face down. Turn it over"), (turned, down.Find("button").GetAttribute("aria-label")));
        Assert.True(down.Find("li").HasAttribute("data-down"));
        Assert.Equal("Number 3, face down", RenderComponent<DrawnChart>(p => p.Add(c => c.Mix, MixEnum.Phoenix2).Add(c => c.Number, 3)).Find("[role=img]").GetAttribute("aria-label"));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-035")]
    [InlineData(null, null)]
    [InlineData(0, "--turn:0")]
    [InlineData(2, "--turn:2")]
    public void ItTurnsOverInItsTurnOrNotAtAll(int? turn, string? style)
    {
        var card = Draw(p => p.Add(c => c.Turns, turn)).Find("li");

        Assert.Equal((turn != null, style), (card.HasAttribute("data-turns"), card.GetAttribute("style")));
    }

    [Theory]
    [InlineData(UiDensity.Compact)]
    [InlineData(UiDensity.Table)]
    public async Task ItsDotsOpenThePagesOwnBoxAndThePageHearsOfThePress(UiDensity density)
    {
        var asked = 0;
        var card = Draw(p => p.Add(c => c.Density, density).Add(c => c.Opens, "card-7").Add(c => c.OnMenu, () => asked++));

        await card.Find(".dots > button").ClickAsync(new MouseEventArgs());

        var dots = card.Find(".dots > button");
        Assert.Equal((1, "card-7", "false", "Change Good Night"), (asked, dots.GetAttribute("popovertarget"), dots.GetAttribute("aria-expanded"), dots.GetAttribute("aria-label")));
        Assert.Empty(Draw(p => p.Add(c => c.Density, density)).FindAll(".dots"));
    }

    private IRenderedComponent<DrawnChart> Draw(Action<ComponentParameterCollectionBuilder<DrawnChart>>? more = null) => RenderComponent<DrawnChart>(p =>
    {
        p.Add(c => c.Chart, SampleDraw.GoodNight).Add(c => c.Mix, MixEnum.Phoenix2);
        more?.Invoke(p);
    });

    private static string Aloud(IRenderedFragment card) => card.Find(".piu-tile > .piu-hide, .name").TextContent;
}

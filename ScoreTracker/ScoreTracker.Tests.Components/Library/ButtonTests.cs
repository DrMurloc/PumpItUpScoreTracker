using Bunit;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ButtonTests : ComponentTestBase
{
    [Fact]
    public void ItIsAButtonWithItsWordsInIt()
    {
        var button = RenderComponent<Button>(p => p.AddChildContent("Share")).Find("button.piu-btn");

        Assert.Equal("Share", button.TextContent);
        Assert.Equal("button", button.GetAttribute("type"));
        Assert.Equal("secondary", button.GetAttribute("data-kind"));
        Assert.Null(button.GetAttribute("data-tone"));
        Assert.Null(button.GetAttribute("data-size"));
    }

    [Fact]
    public void WithAnAddressItIsARealLink()
    {
        var link = RenderComponent<Button>(p => p.Add(b => b.Href, "/Charts").AddChildContent("Charts")).Find("a.piu-btn");

        Assert.Equal("/Charts", link.GetAttribute("href"));
    }

    [Fact]
    public async Task APressIsSent()
    {
        var pressed = 0;
        var button = RenderComponent<Button>(p => p.Add(b => b.OnClick, () => pressed++));

        await button.Find("button").ClickAsync(new MouseEventArgs());

        Assert.Equal(1, pressed);
    }

    [Fact]
    public async Task WhileItWorksTheMarkIsInTheIconsPlaceAndNoPressIsSent()
    {
        var pressed = 0;
        var button = RenderComponent<Button>(p => p
            .Add(b => b.Icon, IconName.Upload).Add(b => b.Busy, true).Add(b => b.OnClick, () => pressed++)
            .AddChildContent("Import scores"));

        await button.Find("button").ClickAsync(new MouseEventArgs());

        Assert.Equal(0, pressed);
        Assert.Equal("true", button.Find("button").GetAttribute("aria-busy"));
        Assert.Single(button.FindAll(".piu-pad"));
        Assert.Empty(button.FindAll("svg"));
        Assert.Null(button.Find("button").GetAttribute("data-bare"));
    }

    [Fact]
    public void WhileItWorksWithoutAnIconTheMarkStandsOverTheWords()
    {
        var button = RenderComponent<Button>(p => p.Add(b => b.Busy, true).AddChildContent("Save"));

        Assert.NotNull(button.Find("button").GetAttribute("data-bare"));
        Assert.Equal("Save", button.Find(".label").TextContent);
    }

    [Fact]
    public void OffSaysWhyAndTheReasonIsReadWithIt()
    {
        var button = RenderComponent<Button>(p => p
            .Add(b => b.Disabled, true).Add(b => b.Why, "Needs 3 players, has 2").AddChildContent("Start round"));

        Assert.True(button.Find("button").HasAttribute("disabled"));
        Assert.Equal("Needs 3 players, has 2",
            button.Find($"#{button.Find("button").GetAttribute("aria-describedby")}").TextContent);
    }

    [Fact]
    public void ALinkThatIsOffGoesNowhere()
    {
        var link = RenderComponent<Button>(p => p.Add(b => b.Href, "/Charts").Add(b => b.Disabled, true)).Find("a");

        Assert.Null(link.GetAttribute("href"));
        Assert.Equal("true", link.GetAttribute("aria-disabled"));
    }

    [Theory]
    [InlineData(1204, "1,204")]
    [InlineData(0, null)]
    [InlineData(null, null)]
    public void ANumberStandsAfterTheWordsAndZeroHidesIt(int? count, string? shown)
    {
        var button = RenderComponent<Button>(p => p.Add(b => b.Count, count));

        Assert.Equal(shown, button.FindAll(".piu-count").SingleOrDefault()?.TextContent);
    }

    [Fact]
    public void ItOpensADialogWithoutTheServerAndCanCloseTheOneItsIn()
    {
        var opens = RenderComponent<Button>(p => p.Add(b => b.Opens, "filters")).Find("button");
        var closes = RenderComponent<Button>(p => p.Add(b => b.ClosesDialog, true)).Find("button");

        Assert.Equal(("filters", "show-modal"), (opens.GetAttribute("commandfor"), opens.GetAttribute("command")));
        Assert.Equal((null, "close"), (closes.GetAttribute("commandfor"), closes.GetAttribute("command")));
    }

    [Fact]
    public void AnythingExtraLandsOnTheElement()
    {
        var button = RenderComponent<Button>(p => p.AddUnmatched("id", "save").AddUnmatched("data-asks", "odin")).Find("button");

        Assert.Equal(("save", "odin"), (button.Id, button.GetAttribute("data-asks")));
    }

    [Fact]
    public void ActionsIsARowAroundItsButtons()
    {
        var row = RenderComponent<Actions>(p => p.AddChildContent<Button>().AddChildContent<Button>());

        Assert.Equal(2, row.FindAll(".piu-actions > .piu-btn").Count);
    }
}

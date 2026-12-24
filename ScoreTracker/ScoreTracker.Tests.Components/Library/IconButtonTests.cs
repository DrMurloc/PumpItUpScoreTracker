using Bunit;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class IconButtonTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "LIB-002")]
    public void ItsNameIsReadAloudAndShown()
    {
        var button = RenderComponent<IconButton>(p => p.Add(b => b.Icon, IconName.Close).Add(b => b.Label, "Close")).Find("button");

        Assert.Equal("Close", button.GetAttribute("aria-label"));
        Assert.Equal("Close", button.GetAttribute("data-tip"));
    }

    [Fact]
    public void ItsNameIsOnlyReadWhereItIsPrintedBesideIt()
    {
        var button = RenderComponent<IconButton>(p => p
            .Add(b => b.Icon, IconName.Close).Add(b => b.Label, "Close").Add(b => b.ShowsName, false)).Find("button");

        Assert.Equal("Close", button.GetAttribute("aria-label"));
        Assert.Null(button.GetAttribute("data-tip"));
    }

    [Fact]
    public void AnOnAndOffButtonSaysWhichItIsAndFillsItsIcon()
    {
        var button = RenderComponent<IconButton>(p => p
            .Add(b => b.Icon, IconName.ToDo).Add(b => b.Label, "To Do").Add(b => b.Pressed, false));
        var off = button.Find("svg").InnerHtml;
        Assert.Equal("false", button.Find("button").GetAttribute("aria-pressed"));

        button.SetParametersAndRender(p => p.Add(b => b.Pressed, true));

        Assert.Equal("true", button.Find("button").GetAttribute("aria-pressed"));
        Assert.NotEqual(off, button.Find("svg").InnerHtml);
    }

    [Fact]
    public void AnyOtherButtonIsNeitherOnNorOff()
    {
        var button = RenderComponent<IconButton>(p => p.Add(b => b.Icon, IconName.Close).Add(b => b.Label, "Close"));

        Assert.Null(button.Find("button").GetAttribute("aria-pressed"));
    }

    [Fact]
    public void ItsNumberIsReadAfterItsName()
    {
        var button = RenderComponent<IconButton>(p => p
            .Add(b => b.Icon, IconName.Filter).Add(b => b.Label, "Filters").Add(b => b.Count, 3));

        Assert.Equal("Filters, 3", button.Find("button").GetAttribute("aria-label"));
        Assert.Equal("Filters", button.Find("button").GetAttribute("data-tip"));
        Assert.Equal("3", button.Find(".piu-count").TextContent);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task NoPressIsSentWhileItIsBusyOrOff(bool busy, bool off)
    {
        var pressed = 0;
        var button = RenderComponent<IconButton>(p => p.Add(b => b.Icon, IconName.Download).Add(b => b.Label, "Download")
            .Add(b => b.Busy, busy).Add(b => b.Disabled, off).Add(b => b.OnClick, () => pressed++));

        await button.Find("button").ClickAsync(new MouseEventArgs());

        Assert.Equal(0, pressed);
    }

    [Fact]
    public void WithAnAddressItIsARealLinkWithTheSameName()
    {
        var link = RenderComponent<IconButton>(p => p
            .Add(b => b.Icon, IconName.Settings).Add(b => b.Label, "Settings").Add(b => b.Href, "/Account")).Find("a.piu-iconbtn");

        Assert.Equal(("/Account", "Settings"), (link.GetAttribute("href"), link.GetAttribute("aria-label")));
    }
}

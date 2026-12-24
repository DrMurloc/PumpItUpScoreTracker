using Bunit;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class MenuTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "LIB-008")]
    public void ThreeDotsNamedAfterItOpenIt()
    {
        var menu = RenderComponent<Menu>(p => p.Add(m => m.Label, "Your comment").AddChildContent<MenuItem>(i => i.AddChildContent("Edit")));
        var (dots, rows) = (menu.Find("button.piu-iconbtn"), menu.Find("[role=menu]"));

        Assert.Equal(("Your comment", rows.Id, "menu", "false"), (dots.GetAttribute("aria-label"), dots.GetAttribute("popovertarget"), dots.GetAttribute("aria-haspopup"), dots.GetAttribute("aria-expanded")));
        Assert.Equal(("Your comment", "Edit"), (rows.GetAttribute("aria-label"), rows.TextContent));
        Assert.True(rows.HasAttribute("popover"));
    }

    [Fact]
    public void AnyButtonCanOpenItAndGetsItsArrow()
    {
        var menu = RenderComponent<Menu>(p => p.Add(m => m.Label, "Compete").Add<Button>(m => m.Opener, b => b.AddChildContent("Compete")));

        Assert.Empty(menu.FindAll(".piu-iconbtn"));
        Assert.Equal((menu.Find("[role=menu]").Id, "menu"), (menu.Find(".piu-btn").GetAttribute("popovertarget"), menu.Find(".piu-btn").GetAttribute("aria-haspopup")));
        Assert.Single(menu.FindAll(".piu-btn > svg[data-end]"));
    }

    [Fact]
    [Trait("Verifies", "LIB-008")]
    public void ARowThatGoesSomewhereIsARealLink()
    {
        var row = Row(p => p.Add(i => i.Href, "/Rivals").Add(i => i.Icon, IconName.Rivals).AddChildContent("Rivals"));

        Assert.Equal(("a", "/Rivals", "menuitem", "Rivals"), (row.LocalName, row.GetAttribute("href"), row.GetAttribute("role"), row.TextContent));
        Assert.Equal("svg", row.FirstElementChild!.LocalName);
    }

    [Theory]
    [InlineData(true, "true", 1)]
    [InlineData(false, "false", 0)]
    public void OneThingToPickSaysWhetherItIsPicked(bool picked, string said, int ticks)
    {
        var row = Row(p => p.Add(i => i.Checked, picked).AddChildContent("Newest"));

        Assert.Equal(("menuitemradio", said, ticks), (row.GetAttribute("role"), row.GetAttribute("aria-checked"), row.QuerySelectorAll("svg[data-check]").Length));
    }

    [Fact]
    public async Task APressIsSentUnlessTheRowIsOff()
    {
        var pressed = 0;
        var row = RenderComponent<MenuItem>(p => p.Add(i => i.OnClick, () => pressed++).Add(i => i.Note, "They see it as you make it").AddChildContent("Copy"));
        await row.Find("button").ClickAsync(new MouseEventArgs());
        Assert.Equal((1, "They see it as you make it"), (pressed, row.Find("small").TextContent));

        row.SetParametersAndRender(p => p.Add(i => i.Disabled, true).Add(i => i.Why, "Nothing is drawn yet"));
        await row.Find("button").ClickAsync(new MouseEventArgs());

        Assert.Equal((1, "Nothing is drawn yet"), (pressed, row.Find("small").TextContent));
        Assert.Equal(("true", false), (row.Find("button").GetAttribute("aria-disabled"), row.Find("button").HasAttribute("disabled")));
    }

    [Fact]
    public void ALinkThatIsOffGoesNowhereAndWithoutAReasonNoRowTakesTheFocus()
    {
        Assert.False(Row(p => p.Add(i => i.Href, "/Rivals").Add(i => i.Disabled, true)).HasAttribute("href"));
        Assert.True(Row(p => p.Add(i => i.Disabled, true)).HasAttribute("disabled"));
    }

    [Fact]
    public void ADangerousRowOpensWhatAsks()
    {
        var row = Row(p => p.Add(i => i.Tone, Tone.Danger).Add(i => i.Opens, "sure").AddChildContent("Delete"));

        Assert.Equal(("danger", "sure", "show-modal"), (row.GetAttribute("data-tone"), row.GetAttribute("commandfor"), row.GetAttribute("command")));
    }

    [Theory]
    [InlineData(null, "Copied")]
    [InlineData("Link copied", "Link copied")]
    public void WhatARowCopiesIsInThePageWithWhatTheButtonSaysAfter(string? said, string says)
    {
        var row = Row(p =>
        {
            p.Add(i => i.Copies, "https://example.com/odin");
            if (said != null) p.Add(i => i.Said, said);
        });

        Assert.Equal(("https://example.com/odin", says, 1), (row.GetAttribute("data-copy"), row.GetAttribute("data-said"), row.QuerySelectorAll("svg[data-tick]").Length));
        Assert.False(Row(p => p.Add(i => i.Icon, IconName.Edit)).HasAttribute("data-said"));
    }

    [Theory]
    [InlineData(null, "hr button")]
    [InlineData("Copy the draw", "hr p button")]
    public void AGroupIsALineAndMaybeAHeadingOverItsRows(string? label, string drawn)
    {
        var menu = RenderComponent<Menu>(p => p.Add(m => m.Label, "Your draw").AddChildContent<MenuGroup>(g => g.Add(x => x.Label, label).AddChildContent<MenuItem>()));

        Assert.Equal(drawn.Split(' '), menu.Find("[role=menu]").Children.Select(e => e.LocalName));
        Assert.Equal(label, menu.FindAll("p.piu-eyebrow").SingleOrDefault()?.TextContent);
    }

    private AngleSharp.Dom.IElement Row(Action<ComponentParameterCollectionBuilder<MenuItem>> settings) => RenderComponent(settings).Find("[role^=menuitem]");
}

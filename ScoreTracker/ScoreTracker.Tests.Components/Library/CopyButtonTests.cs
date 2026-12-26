using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class CopyButtonTests : ComponentTestBase
{
    private const string Invite = "https://piuscores.arroweclip.se/Rivals/Invite/7Q4K-2M9X-BTRH";

    [Fact]
    [Trait("Verifies", "LIB-013")]
    public void WhatItCopiesAndEveryWordItSaysAfterIsInThePageBeforeThePress()
    {
        var button = RenderComponent<CopyButton>(p => p.Add(b => b.Label, "Copy link").Add(b => b.Text, Invite)).Find("button.piu-btn");

        Assert.Equal((Invite, "Copied", "Copy link"), (button.GetAttribute("data-copy"), button.GetAttribute("data-said"), button.QuerySelector(".label")!.TextContent));
        Assert.Equal(["Copy it from here", "It’s selected. Press {0}.", "It’s selected. Hold it, then pick Copy."], button.GetAttribute("data-hand")!.Split('|'));
        Assert.Single(button.QuerySelectorAll("svg[data-tick]"));
    }

    [Fact]
    public void WithoutWordsItIsAnIconThatSaysWhatItCopies()
    {
        var button = RenderComponent<CopyButton>(p => p.Add(b => b.Label, "Copy invite link").Add(b => b.Text, Invite).Add(b => b.IconOnly, true).Add(b => b.Said, "Link copied")).Find("button.piu-iconbtn");

        Assert.Equal(("Copy invite link", "Copy invite link", "Link copied", ""), (button.GetAttribute("aria-label"), button.GetAttribute("data-tip"), button.GetAttribute("data-said"), button.TextContent));
    }

    [Fact]
    public void SharingHandsOverThePageItsTitleAndAPicture()
    {
        var odin = RenderComponent<ShareButton>(p => p.Add(b => b.Label, "Share").Add(b => b.Href, "/Charts/phoenix-2/odin/d23").Add(b => b.Title, "Odin D23").Add(b => b.Picture, "/card.png")).Find("button");
        var here = RenderComponent<ShareButton>(p => p.Add(b => b.Label, "Share").Add(b => b.IconOnly, true)).Find("button.piu-iconbtn");

        Assert.Equal(("/Charts/phoenix-2/odin/d23", "Odin D23", "/card.png", "Link copied"),
            (odin.GetAttribute("data-share"), odin.GetAttribute("data-title"), odin.GetAttribute("data-picture"), odin.GetAttribute("data-said")));
        Assert.Equal(("", null, "Share"), (here.GetAttribute("data-share"), here.GetAttribute("data-title"), here.GetAttribute("aria-label")));
    }

    [Fact]
    [Trait("Verifies", "LIB-013")]
    public void EverythingThatCopiesHasTheSameWordsToTakeItByHand()
    {
        var words = RenderComponent<CopyButton>(p => p.Add(b => b.Label, "Copy").Add(b => b.Text, Invite)).Find("[data-copy]").GetAttribute("data-hand");
        var code = RenderComponent<CodeBlock>(p => p.Add(c => c.Label, "Webhook address").Add(c => c.Text, Invite)).Find("[data-copy]");
        var row = RenderComponent<MenuItem>(p => p.Add(i => i.Copies, Invite).AddChildContent("Copy link")).Find("[data-copy]");
        var facts = RenderComponent<FactRows>(p => p.Add(f => f.Items, [new Fact("Webhook address", "set-planner.example") { Copy = Invite }])).Find("[data-copy]");

        Assert.All(new[] { code, row, facts }, each => Assert.Equal((Invite, words), (each.GetAttribute("data-copy"), each.GetAttribute("data-hand"))));
    }
}

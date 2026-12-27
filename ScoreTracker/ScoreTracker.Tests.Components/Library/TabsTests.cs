using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class TabsTests : ComponentTestBase
{
    private static readonly TabItem[] Pages = [new("This Week", "/OfficialLeaderboards"), new("Rankings", "/OfficialLeaderboards/Rankings"), new("Players", "/OfficialLeaderboards?view=players"), new("What It Takes", "/OfficialLeaderboards/WhatItTakes")];

    private static readonly TabItem[] Parts = [new("Scores", "scores"), new("Comments", "comments") { Count = 3 }, new("Stats", "stats") { Counting = true }];

    [Theory]
    [Trait("Verifies", "LIB-017")]
    [InlineData("/OfficialLeaderboards", "This Week")]
    [InlineData("/officialleaderboards/rankings?board=S22&page=3", "Rankings")]
    [InlineData("/OfficialLeaderboards?page=2&view=players", "Players")]
    [InlineData("/OfficialLeaderboards/Rankings/2025", null)]
    public void WithAddressesThePageYouAreOnIsTheOpenOne(string here, string? open)
    {
        Services.GetRequiredService<FakeNavigationManager>().NavigateTo(here);

        var tabs = Draw(Pages);

        Assert.Equal(open == null ? [] : [open], tabs.FindAll("nav > a[aria-current=page]").Select(link => link.TextContent));
        Assert.Equal(Pages.Select(page => page.AddressOrKey), tabs.FindAll("nav > a").Select(link => link.GetAttribute("href")));
    }

    [Fact]
    public void AHiddenTabLeavesTheRowButNeverWhileYouAreOnIt()
    {
        TabItem[] pages = [.. Pages[..3], Pages[3] with { Hidden = true }];

        Assert.DoesNotContain("What It Takes", Draw(pages).Markup);
        Assert.Contains("What It Takes", Draw(pages, p => p.Add(t => t.Value, "/OfficialLeaderboards/WhatItTakes")).Markup);
    }

    [Fact]
    public async Task APartIsDrawnWhenItIsFirstOpenedAndThenKept()
    {
        this.RenderInteractive();
        var opened = new List<string>();
        var tabs = Draw(Parts, p => p.Add(t => t.ChildContent, part => $"The {part}").Add(t => t.ValueChanged, EventCallback.Factory.Create<string>(this, opened.Add)));
        Assert.Equal(["The scores"], tabs.FindAll("[role=tabpanel]").Select(part => part.TextContent));

        await tabs.FindAll("[role=tab]")[1].ClickAsync(new MouseEventArgs());

        Assert.Equal(["comments"], opened);
        Assert.Equal([("The scores", true), ("The comments", false)], tabs.FindAll("[role=tabpanel]").Select(part => (part.TextContent, part.HasAttribute("hidden"))));
        Assert.Equal(["false", "true", "false"], tabs.FindAll("[role=tab]").Select(tab => tab.GetAttribute("aria-selected")));
        Assert.Equal(["-1", null, "-1"], tabs.FindAll("[role=tab]").Select(tab => tab.GetAttribute("tabindex")));
    }

    [Fact]
    public async Task APageThatKeepsAnotherPartOpenWins()
    {
        this.RenderInteractive();
        var tabs = Draw(Parts, p => p.Add(t => t.ChildContent, part => $"The {part}").Add(t => t.Value, "scores"));

        await tabs.FindAll("[role=tab]")[1].ClickAsync(new MouseEventArgs());

        Assert.Equal("Scores", tabs.Find("[aria-selected=true]").TextContent);
        Assert.Equal("The scores", tabs.Find("[role=tabpanel]:not([hidden])").TextContent);
    }

    [Fact]
    public void OnAPageThatStaysPlainEveryPartIsThereForTheScriptToShow()
    {
        this.RenderStatic();

        var tabs = Draw(Parts, p => p.Add(t => t.ChildContent, part => $"The {part}"));

        Assert.Equal(["The scores", "The comments", "The stats"], tabs.FindAll("[role=tabpanel]").Select(part => part.TextContent));
        Assert.Single(tabs.FindAll("[role=tabpanel]:not([hidden])"));
    }

    [Theory]
    [InlineData("everyone", "13")]
    [InlineData("rivals", "4")]
    [InlineData("owls", null)]
    [InlineData("crew", "13")]
    public void OnAPageWithGroupsTheCountIsTheOneOfTheGroupThatIsPicked(string picked, string? count)
    {
        var groups = new PlayerGroups(new[] { "everyone", "rivals", "owls", "crew" }.Select(id => new PlayerGroup(id, id)).ToArray(), picked);

        var tabs = Draw([new("Latest", "/Latest") { Count = 13, CountIn = new Dictionary<string, int> { ["rivals"] = 4, ["owls"] = 0 } }], p => p.Add(t => t.Groups, groups));

        Assert.Equal(count, tabs.FindAll(".piu-count:not([hidden])").Select(each => each.TextContent).SingleOrDefault());
    }

    [Fact]
    public void ACountStandsBehindTheNameKeepsItsPlaceWhileItComesAndNoneSaysNothing()
    {
        var tabs = Draw([.. Pages[..2], new TabItem("Manage", "/a") { Count = 1204 }, new TabItem("Members", "/b") { Count = 0 }, new TabItem("Activity", "/c") { Counting = true }]);

        Assert.Equal(["1,204", ""], tabs.FindAll(".piu-count").Select(count => count.TextContent));
        Assert.Contains("piu-skel", tabs.FindAll(".piu-count")[1].ClassName);
    }

    private IRenderedComponent<Tabs> Draw(TabItem[] items, Action<ComponentParameterCollectionBuilder<Tabs>>? more = null) => RenderComponent<Tabs>(p =>
    {
        p.Add(t => t.Label, "Official Leaderboards").Add(t => t.Items, items);
        more?.Invoke(p);
    });
}

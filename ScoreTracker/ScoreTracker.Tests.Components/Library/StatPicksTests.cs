using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class StatPicksTests : ComponentTestBase
{
    private static readonly Choice<string>[] Week = [new("played", "played, 8 today") { Figure = "26" }, new("titles", "titles") { Figure = "+27" }, new("folders", "folders cleared")];

    private readonly List<string> _heard = [];

    public StatPicksTests()
    {
        this.RenderInteractive();
    }

    [Theory]
    [Trait("Verifies", "LIB-029")]
    [InlineData("played", "true false false", false)]
    [InlineData("titles", "false true false", true)]
    [InlineData("levels", "false false false", false)]
    public void EachIsANumberAndAWordAndAtMostOneIsOn(string on, string pressed, bool isGold)
    {
        var row = Draw(on);

        Assert.Equal(["26 played, 8 today", "+27 titles", "folders cleared"], row.FindAll("li > button").Select(button => button.TextContent.Trim()));
        Assert.Equal(pressed.Split(' '), row.FindAll("li > button").Select(button => button.GetAttribute("aria-pressed")));
        Assert.Equal(isGold, row.Find(".piu-statpicks").HasAttribute("data-earned"));
        Assert.Equal("What lights the faces", row.Find("ul").GetAttribute("aria-label"));
    }

    [Fact]
    [Trait("Verifies", "LIB-029")]
    public void OneWithoutANumberKeepsItsPlaceAndOnlyTheEyeIsTold()
    {
        var last = Draw("played").FindAll("li > button")[2];

        Assert.True(last.HasAttribute("data-none"));
        Assert.Equal(["aria-pressed", "data-none", "data-of", "type"], last.Attributes.Select(each => each.Name).Order());
    }

    [Fact]
    public async Task ThePageHearsWhichOneIsOn()
    {
        var row = Draw("played");

        await row.Find(".piu-statpicks").TriggerEventAsync("onlightpicked", new LightPickedEventArgs { Number = 3, To = "titles" });

        Assert.Equal(["titles"], _heard);
        Assert.Equal("3", row.Find(".piu-statpicks").GetAttribute("data-hears"));
    }

    [Fact]
    [Trait("Verifies", "LIB-014")]
    public void ItNeedsTheConnectionOnlyWhereThePageListens()
    {
        Assert.False(Draw("played").Find(".piu-statpicks").HasAttribute("data-local"));

        var alone = RenderComponent<StatPicks<string>>(p => p.Add(r => r.Label, "What lights the map").Add(r => r.Items, Week)).Find(".piu-statpicks");

        Assert.True(alone.HasAttribute("data-local"));
        Assert.False(alone.HasAttribute("data-hears"));
    }

    [Fact]
    public void WhatTheyCoverStandsOverThemAndTheWayOnAcrossFromIt()
    {
        var row = Draw("played", p => p.Add(r => r.Covers, "<b>Europe</b>, last 7 days").Add(r => r.End, "<a href=\"#\">Ranking</a>"));

        Assert.Equal(("Europe, last 7 days", "Ranking"), (row.Find(".over > p").TextContent, row.Find(".over > a").TextContent));
        Assert.Empty(Draw("played").FindAll(".over"));
    }

    private IRenderedComponent<StatPicks<string>> Draw(string on, Action<ComponentParameterCollectionBuilder<StatPicks<string>>>? more = null) => RenderComponent<StatPicks<string>>(p =>
    {
        p.Add(r => r.Label, "What lights the faces").Add(r => r.Items, Week).Add(r => r.Value, on).Add(r => r.ValueChanged, EventCallback.Factory.Create<string>(this, _heard.Add));
        more?.Invoke(p);
    });
}

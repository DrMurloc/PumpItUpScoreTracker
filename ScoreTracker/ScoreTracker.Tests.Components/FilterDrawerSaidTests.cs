using Bunit;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using ScoreTracker.Web.Components.ChartList;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class FilterDrawerSaidTests : ComponentTestBase
{
    private static readonly AMixToFilter Charts = new AMixToFilter().With("Slam S20", chart => chart, ["Twists"]).With("Slam D21");

    private readonly List<FilterPart?> _opened = [];
    private readonly List<string> _without = [];
    private int _cleared;

    private IRenderedComponent<FilterDrawerSaid> Said(string filter, string? quick = null)
    {
        this.RenderInteractive();
        return RenderComponent<FilterDrawerSaid>(with => with
            .Add(said => said.Conditions, Charts.Options(filter).Conditions.Select(condition => condition with { IsAQuickFilter = condition.Text == quick }).ToArray())
            .Add(said => said.Mixes, [MixEnum.Phoenix2]).Add(said => said.Opens, "filters").Add(said => said.OnOpen, _opened.Add)
            .Add(said => said.OnTakeOut, condition => _without.Add(condition.Without)).Add(said => said.OnClear, () => _cleared++));
    }

    private static string[] Words(IRenderedFragment said, string which) => said.FindAll($".piece{which} > button:first-child").Select(piece => piece.TextContent.Trim()).ToArray();

    [Fact]
    [Trait("Verifies", "CHLIST-018")]
    public async Task EachConditionStandsInWordsWithACrossAndLeadsToWhereItIsSaid()
    {
        var said = Said("level = S22 and skill = 'Twists' and passed = false and (songType = 'Remix' or bpm >= 180)", quick: "passed = false");

        Assert.Equal(["S22", "With Twists", "Song type: Remix or BPM: 180 and up"], Words(said, ""));
        Assert.Equal(["Without S22", "Without With Twists", "Without Song type: Remix or BPM: 180 and up"], said.FindAll(".out").Select(cross => cross.GetAttribute("aria-label")!));

        await said.FindAll(".piece > button:first-child")[1].ClickAsync(new MouseEventArgs());
        await said.FindAll(".piece > button:first-child")[2].ClickAsync(new MouseEventArgs());
        await said.FindAll(".out")[0].ClickAsync(new MouseEventArgs());
        await said.Find(".clear").ClickAsync(new MouseEventArgs());

        Assert.Equal([FilterPart.Skills, null], _opened);
        Assert.Equal(["skill = 'Twists' and passed = false and (songType = 'Remix' or bpm >= 180)"], _without);
        Assert.Equal(1, _cleared);
    }

    [Theory]
    [InlineData("savedIn = none", "On neither of your lists")]
    [InlineData("savedIn <> none", "On one of your lists")]
    [InlineData("savedIn <> 'To Do'", "Not on your To Do list")]
    [InlineData("savedIn <> 'Favorites'", "Not in your Favorites")]
    [InlineData("stepArtist = none", "Step artist not known")]
    [InlineData("artist = none", "Song artist not known")]
    public void WhatIsntThereHasWordsOfItsOwn(string filter, string says) => Assert.Equal([says], Words(Said(filter), ""));

    [Fact]
    [Trait("Verifies", "CHLIST-018")]
    public void WhereThereIsNoRoomForAllOfThemTheLastPlaceSaysHowManyMoreThereAre()
    {
        var said = Said("level = S22 and skill = 'Twists' and bpm >= 200 and nps <= 4 and debut = true and songType = 'Remix'");

        Assert.Equal(["S22", "With Twists", "BPM 200 and up", "Notes per second up to 4", "2 more"], Words(said, ":not([data-wide], [data-look=narrow])"));
        Assert.Equal(["S22", "With Twists", "4 more"], Words(said, ":not([data-narrow], [data-look=wide])"));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-018")]
    public async Task TheSameConditionTwiceIsSaidTwiceAlsoOnceItIsDrawnAgain()
    {
        var said = Said("bpm >= 180 and skill = 'Twists'");
        said.SetParametersAndRender(with => with.Add(each => each.Conditions, Charts.Options("bpm >= 180 and skill = 'Twists' and bpm >= 180").Conditions));
        said.SetParametersAndRender(with => with.Add(each => each.Conditions, Charts.Options("skill = 'Twists' and bpm >= 180 and bpm >= 180").Conditions));

        Assert.Equal(["With Twists", "BPM 180 and up", "BPM 180 and up"], Words(said, ""));

        await said.FindAll(".out")[2].ClickAsync(new MouseEventArgs());
        Assert.Equal(["skill = 'Twists' and bpm >= 180"], _without);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-018")]
    public void OneAloneHasNoClearAndWhatAQuickFilterSaysIsntSaidAgain()
    {
        Assert.Empty(Said("level = S22").FindAll(".clear"));
        Assert.Equal("", Said("passed = false", quick: "passed = false").Markup.Trim());
    }
}

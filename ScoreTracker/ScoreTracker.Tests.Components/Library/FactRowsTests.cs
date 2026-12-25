using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class FactRowsTests : ComponentTestBase
{
    private const string Webhook = "https://set-planner.example/hooks/piu-scores/imports?mix=phoenix2";

    [Fact]
    public void EachNameIsReadWithItsValue()
    {
        var facts = Draw(new Fact("Song by", "Doin"), new Fact("Length", "2:01"));

        Assert.Equal([("Song by", "Doin"), ("Length", "2:01")],
            facts.FindAll("dl.piu-factrows > .fact").Select(fact => (fact.QuerySelector("dt")!.TextContent, fact.QuerySelector("dd")!.TextContent)));
    }

    [Theory]
    [Trait("Verifies", "LIB-010")]
    [InlineData(null)]
    [InlineData("")]
    public void WhatNobodyKnowsSaysSo(string? value)
    {
        Assert.Equal("Unknown", Draw(new Fact("Steps by", value)).Find("dd > .none").TextContent);
    }

    [Fact]
    public void AValueCanBeALinkOrSomethingDrawnAndANameCanBeExplained()
    {
        RenderFragment drawn = builder => builder.AddMarkupContent(0, "<b>D21</b>");
        var facts = Draw(new Fact("Channel", "Original") { Href = "/Charts" }, new Fact("Phoenix 2", drawn), new Fact("Notes", "1,189") { Help = "Every arrow counts." });

        Assert.Equal(("/Charts", "Original"), (facts.Find("dd > a.piu-link").GetAttribute("href"), facts.Find("dd > a").TextContent));
        Assert.Equal("D21", facts.Find("dd > b").TextContent);
        Assert.Equal("About Notes", facts.Find("dt .piu-help-mark").GetAttribute("aria-label"));
    }

    [Fact]
    public void WhatOneWouldTypeSomewhereElseHasAButtonThatCopiesIt()
    {
        var facts = Draw(new Fact("Webhook address", "set-planner.example") { Copy = Webhook });
        var button = facts.Find("dd > code + button");

        Assert.Equal("set-planner.example", facts.Find("dd > code").TextContent);
        Assert.Equal((Webhook, "Copy webhook address", "Copied"), (button.GetAttribute("data-copy"), button.GetAttribute("aria-label"), button.GetAttribute("data-said")));
    }

    [Fact]
    public void AValueOfMoreThanThirtyEightLettersSaysItIsLongAlsoWhenItIsDrawn()
    {
        RenderFragment drawn = builder => builder.AddMarkupContent(0, $"<b>{new string('a', 39)}</b>");
        var facts = Draw(new Fact("A", new string('a', 38)), new Fact("B", new string('a', 39)), new Fact("C", drawn));

        Assert.Equal([false, true, true], facts.FindAll(".fact").Select(fact => fact.HasAttribute("data-long")));
    }

    [Theory]
    [InlineData(1, false, null, false)]
    [InlineData(2, true, "2", true)]
    public void HowManyStandOnALineAndWhereTheNamesGoIsSaidOnce(int perLine, bool above, string? pairs, bool isAbove)
    {
        var list = RenderComponent<FactRows>(p => p.Add(f => f.Items, [new Fact("Length", "2:01")]).Add(f => f.PerLine, perLine).Add(f => f.LabelsAbove, above)).Find("dl");

        Assert.Equal((pairs, isAbove), (list.GetAttribute("data-pairs"), list.HasAttribute("data-above")));
    }

    private IRenderedComponent<FactRows> Draw(params Fact[] facts) => RenderComponent<FactRows>(p => p.Add(f => f.Items, facts));
}

using Bunit;
using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class TagTests : ComponentTestBase
{
    public static TheoryData<TierColor> Tiers => new(Enum.GetValues<TierColor>().Except([TierColor.None]));

    [Fact]
    public void ItIsTextAndNothingToPress()
    {
        var tag = RenderComponent<Tag>(p => p.Add(t => t.Words, "Draft").Add(t => t.Icon, IconName.Private)).Find("span.piu-tag");

        Assert.Equal("Draft", tag.TextContent);
        Assert.Equal("true", tag.QuerySelector("svg")!.GetAttribute("aria-hidden"));
        Assert.Null(tag.GetAttribute("tabindex"));
        Assert.Null(tag.GetAttribute("data-tone"));
    }

    [Theory]
    [InlineData(Tone.Plain, "ok")]
    [InlineData(Tone.Danger, "danger")]
    public void WhatIsHappeningNowIsGoodUnlessItSaysOtherwiseAndHasADot(Tone tone, string color)
    {
        var tag = RenderComponent<Tag>(p => p.Add(t => t.Words, "Live").Add(t => t.Live, true).Add(t => t.Tone, tone).Add(t => t.Icon, IconName.Timer)).Find(".piu-tag");

        Assert.Equal((color, true), (tag.GetAttribute("data-tone"), tag.HasAttribute("data-live")));
        Assert.Equal("dot", Assert.Single(tag.Children).ClassName);
    }

    [Theory]
    [MemberData(nameof(Tiers))]
    [Trait("Verifies", "LIB-001")]
    public void ATierHasItsColorFromThePalette(TierColor tier)
    {
        var tag = RenderComponent<Tag>(p => p.Add(t => t.Words, "S").Add(t => t.Tier, tier)).Find(".piu-tag");
        var name = tag.GetAttribute("style")!["--tier:var(".Length..^1];

        Assert.True(tag.HasAttribute("data-tier"));
        Assert.Contains($"{name}:", Palettes.LibraryVariables);
    }

    [Fact]
    public void TiersThatAreWrittenAlikeInTheGameAreTheColorsOfTheSameName()
    {
        Assert.Equal(["--rarity-prism", "--diff-very-hard", "--diff-overrated", "--grade-ssplus", "--grade-f"],
            new[] { TierColor.Highest, TierColor.VeryHard, TierColor.Overrated, TierColor.SSPlus, TierColor.F }
                .Select(tier => RenderComponent<Tag>(p => p.Add(t => t.Tier, tier)).Find(".piu-tag").GetAttribute("style")!["--tier:var(".Length..^1]));
    }
}

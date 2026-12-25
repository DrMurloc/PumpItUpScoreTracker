using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class TierSectionTests : ComponentTestBase
{
    [Fact]
    public void ItIsTheBrowsersOwnFoldWithItsNameItsNumberAndItsNote()
    {
        var tier = Tier("Very High", TierColor.VeryHigh);

        Assert.True(tier.Find("details.piu-band").HasAttribute("open"));
        Assert.Equal(["Very High", "6", "6 of 6 in your top 50"], tier.FindAll("summary > :not(svg)").Select(word => word.TextContent));
        Assert.Equal("--band:var(--rarity-sapphire)", tier.Find("details").GetAttribute("style"));
        Assert.False(tier.Find("details").HasAttribute("data-none"));
    }

    [Fact]
    public void AWeekHasNoBarAndAListThatIsAlwaysOpenHasNothingToPress()
    {
        var week = RenderComponent<TierSection>(p => p.Add(t => t.Title, "Week of 19 Oct").Add(t => t.Folds, false).AddChildContent("<p>charts</p>"));

        Assert.True(week.Find("section.piu-band").HasAttribute("data-none"));
        Assert.Null(week.Find("section").GetAttribute("style"));
        Assert.Equal("Week of 19 Oct", week.Find("header > h3").TextContent);
        Assert.Empty(week.FindAll("details, summary, svg"));
    }

    [Theory]
    [InlineData("tiers-high", "High")]
    [InlineData(null, "High")]
    public void AnotherTierUnderTheSameTagIsANewOneSoItDoesNotTakeOverWhatWasFolded(string? rememberAs, string title)
    {
        var tier = Tier("Very High", TierColor.VeryHigh, rememberAs == null ? null : "tiers-very-high");
        var before = tier.FindComponent<Inside>().Instance;

        tier.SetParametersAndRender(p => p.Add(t => t.Note, "5 of 6 in your top 50"));
        Assert.Same(before, tier.FindComponent<Inside>().Instance);

        tier.SetParametersAndRender(p => p.Add(t => t.Title, title).Add(t => t.RememberAs, rememberAs));
        Assert.NotSame(before, tier.FindComponent<Inside>().Instance);
    }

    private IRenderedComponent<TierSection> Tier(string title, TierColor color, string? rememberAs = null) => RenderComponent<TierSection>(p => p.Add(t => t.Title, title).Add(t => t.Color, color).Add(t => t.Count, 6)
        .Add(t => t.Note, "6 of 6 in your top 50").Add(t => t.RememberAs, rememberAs).AddChildContent<Inside>());

    private sealed class Inside : ComponentBase;
}

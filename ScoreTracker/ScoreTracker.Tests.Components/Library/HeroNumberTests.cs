using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class HeroNumberTests : ComponentTestBase
{
    [Fact]
    public void ItsNameIsAboveItAndTheAnswerInWordsUnderIt()
    {
        var number = RenderComponent<HeroNumber>(p => p.Add(x => x.Label, "PUMBILITY").Add(x => x.Value, "17,737.55").Add(x => x.Note, "#754 in the world")
            .Add(x => x.Ink, HeroInk.Gold).Add(x => x.Size, Size.Large).Add(x => x.Change, "<i>+36</i>").Add(x => x.Lead, "<img>"));

        Assert.Equal(["PUMBILITY", "17,737.55+36", "#754 in the world"], number.Find(".say").Children.Select(e => e.TextContent));
        Assert.Equal("17,737<i>.55</i>", number.Find(".figure > .n").InnerHtml);
        Assert.Equal(("gold", "large"), (number.Find(".piu-hero").GetAttribute("data-ink"), number.Find(".piu-hero").GetAttribute("data-size")));
        Assert.Equal("lead", number.Find(".piu-hero").FirstElementChild!.ClassName);
    }

    [Theory]
    [Trait("Verifies", "LIB-010")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("-")]
    public void WithoutANumberItIsAMutedDashWhateverItsInk(string? value)
    {
        var number = RenderComponent<HeroNumber>(p => p.Add(x => x.Label, "Hardmode").Add(x => x.Value, value).Add(x => x.Ink, HeroInk.Gold));

        Assert.Equal(("–", "muted"), (number.Find(".n").TextContent, number.Find(".piu-hero").GetAttribute("data-ink")));
    }

    [Theory]
    [InlineData("17,737.55", 3.96, .065)]
    [InlineData("986,593", 3.23, .04)]
    [InlineData("22,32", 2.23, .045)]
    [InlineData(null, .5, .025)]
    public void ItSaysHowWideItIsSoThatItFitsAnyRoom(string? value, double ems, double lean)
    {
        Assert.Equal(FormattableString.Invariant($"--em:{ems};--lean:{lean}"),
            RenderComponent<HeroNumber>(p => p.Add(x => x.Label, "Best score").Add(x => x.Value, value)).Find(".figure").GetAttribute("style"));
    }

    [Theory]
    [InlineData("17,737.55", "17,737", ".55")]
    [InlineData("17.737,55", "17.737", ",55")]
    [InlineData("+36.20", "+36", ".20")]
    [InlineData("42,587", "42,587", null)]
    [InlineData("2 days, 5 hours", "2 days, 5 hours", null)]
    [InlineData("1:45:00", "1:45:00", null)]
    public void OnlyTheCentsAreQuiet(string value, string whole, string? cents)
    {
        var number = RenderComponent<HeroNumber>(p => p.Add(x => x.Label, "Total").Add(x => x.Value, value)).Find(".n");

        Assert.Equal((whole + cents, cents), (number.TextContent, number.QuerySelector("i")?.TextContent));
    }

    [Fact]
    public void WhenItChangesInFrontOfYouItCountsFromWhatItWasAndIsReadOnce()
    {
        var number = RenderComponent<HeroNumber>(p => p.Add(x => x.Label, "PUMBILITY").Add(x => x.Value, "17,701.20"));
        Assert.Empty(number.FindAll("[data-count-from]"));

        number.SetParametersAndRender(p => p.Add(x => x.Value, "17,737.55"));
        Assert.Equal(("17701", "17,737"), (number.Find("[data-count-from]").GetAttribute("data-count-from"), number.Find("[data-count-from]").TextContent));
        Assert.Equal("17,737.55", number.Find(".n > .piu-hide").TextContent);
        Assert.Equal("true", number.Find(".n > :not(.piu-hide)").GetAttribute("aria-hidden"));

        number.SetParametersAndRender(p => p.Add(x => x.Note, "Up 55 places"));
        Assert.Equal("17701", number.Find("[data-count-from]").GetAttribute("data-count-from"));
    }

    [Fact]
    public void OneThatIsLoadedAgainIsSimplyThereAndCountsWhenItChangesNext()
    {
        var number = RenderComponent<HeroNumber>(p => p.Add(x => x.Label, "PUMBILITY").Add(x => x.Value, "17,701.20"));
        number.SetParametersAndRender(p => p.Add(x => x.Value, "17,737.55"));

        number.SetParametersAndRender(p => p.Add(x => x.Load, Load.First));
        number.SetParametersAndRender(p => p.Add(x => x.Load, Load.Ready));
        Assert.Empty(number.FindAll("[data-count-from]"));
        Assert.Equal("17,737.55", number.Find(".n").TextContent);

        number.SetParametersAndRender(p => p.Add(x => x.Value, "17,802.45"));
        Assert.Equal("17737", number.Find("[data-count-from]").GetAttribute("data-count-from"));
    }

    [Theory]
    [InlineData("–", "17,701.20")]
    [InlineData("S+", "SS")]
    [InlineData("1:45:00", "1:44:59")]
    [InlineData("17,701.20", null)]
    [InlineData("2 days, 5 hours", "2 days, 4 hours")]
    public void WhatIsNoCountIsSimplyThere(string? was, string? now)
    {
        var number = RenderComponent<HeroNumber>(p => p.Add(x => x.Label, "Total").Add(x => x.Value, was));

        number.SetParametersAndRender(p => p.Add(x => x.Value, now));

        Assert.Empty(number.FindAll("[data-count-from]"));
        Assert.Equal(now ?? "–", number.Find(".n").TextContent);
    }

    [Fact]
    public void ItGlowsWhenALineWasCrossedAndIsAGreyShapeUntilItIsThere()
    {
        var waits = RenderComponent<HeroNumber>(p => p.Add(x => x.Label, "PUMBILITY").Add(x => x.Value, null).Add(x => x.Load, Load.First).Add(x => x.Change, "<i>+36</i>"));

        Assert.NotNull(RenderComponent<HeroNumber>(p => p.Add(x => x.Label, "PUMBILITY").Add(x => x.Value, "17,802.45").Add(x => x.Crossed, true)).Find(".piu-hero").GetAttribute("data-crossed"));
        Assert.Equal("true", waits.Find(".piu-hero").GetAttribute("aria-busy"));
        Assert.Equal("--em:3.96;--lean:0", waits.Find(".figure").GetAttribute("style"));
        Assert.Empty(waits.FindAll(".change"));
    }
}

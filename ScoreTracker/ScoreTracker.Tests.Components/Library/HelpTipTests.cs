using Bunit;
using Microsoft.Extensions.Localization;
using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class HelpTipTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "LIB-005")]
    public void TheMarkSaysWhatItExplainsAndLeadsToItsBox()
    {
        var tip = RenderComponent<HelpTip>(p => p.Add(t => t.Label, "Gain").Add(t => t.Text, "What it would add."));
        var mark = tip.Find("button");
        var box = tip.Find("[popover]");

        Assert.Equal(("?", "About Gain", "false"), (mark.TextContent, mark.GetAttribute("aria-label"), mark.GetAttribute("aria-expanded")));
        Assert.Equal(box.Id, mark.GetAttribute("popovertarget"));
        Assert.Equal(("What it would add.", "Gain"), (box.TextContent, box.GetAttribute("aria-label")));
    }

    [Fact]
    public void TwoOfTheSameHaveABoxEach()
    {
        var tips = RenderComponent<Actions>(p => p.AddChildContent<HelpTip>(t => t.Add(x => x.Text, HelpText.Peers))
            .AddChildContent<HelpTip>(t => t.Add(x => x.Text, HelpText.Peers)));

        Assert.Equal(2, tips.FindAll("[popover]").Select(box => box.Id).Distinct().Count());
    }

    [Fact]
    public void InASentenceItIsTheWordItself()
    {
        var mark = RenderComponent<HelpTip>(p => p.Add(t => t.Text, HelpText.Peers).Add(t => t.Word, "peers")).Find("button");

        Assert.Equal(("peers", "piu-term piu-help-mark"), (mark.TextContent, mark.ClassName));
        Assert.Null(mark.GetAttribute("aria-label"));
    }

    [Fact]
    public void OneOfTheSitesOwnBringsItsNameAndItsLink()
    {
        var tip = RenderComponent<HelpTip>(p => p.Add(t => t.Text, HelpText.Pumbility));

        Assert.Equal("About PUMBILITY", tip.Find("button").GetAttribute("aria-label"));
        Assert.StartsWith("The sum of your 50 best-rated charts.", tip.Find("[popover]").TextContent);
        Assert.Equal(("/PumbilityCalculator", "How it works"), (tip.Find("a").GetAttribute("href"), tip.Find("a").TextContent));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, "sum", "steps", "five", "marks")]
    [InlineData(MixEnum.Phoenix, "sum", "steps", "five", "marks")]
    [InlineData(MixEnum.Rise, "sum", "steps", "five", "marks")]
    [InlineData(MixEnum.RiseArcade, "sum", "steps", "five", "marks")]
    [InlineData(MixEnum.XX, null, null, null, null)]
    public void TheSitesOwnBringTheirPictureWhereTheMixHasWhatItShows(MixEnum mix, string? pumbility, string? level, string? projected, string? plates)
    {
        HelpText[] all = [HelpText.Pumbility, HelpText.CompetitiveLevel, HelpText.ProjectedScore, HelpText.Plates];

        Assert.Equal([pumbility, level, projected, plates], all.Select(text => In(mix, text).FindAll(".art > span").SingleOrDefault()?.ClassName));
        Assert.Equal(mix.AwardsOf().Select(plate => plate.GetName(mix)).Order(), In(mix, HelpText.Plates).FindAll(".marks > img").Select(picture => picture.GetAttribute("alt")).Order());
        Assert.Empty(In(mix, HelpText.Peers).FindAll(".art"));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    public void WhatOneChartIsWorthIsCountedAsTheMixDoes(MixEnum mix)
    {
        var sum = In(mix, HelpText.Pumbility).Find(".sum");
        var numbers = sum.QuerySelectorAll("b").Where(number => !number.Matches("[data-instead] *")).Select(number => double.Parse(number.TextContent.Trim('(', ')'))).ToArray();
        var (worth, each) = (numbers[^1], numbers[1..^1].Sum());

        Assert.InRange(numbers[0] * each, worth - .6 * each, worth + .6 * each);
        Assert.EndsWith(GamePictures.Letter(PhoenixLetterGrade.SS, false, mix), sum.QuerySelectorAll("img")[1].GetAttribute("src"));
    }

    [Fact]
    public void ATitleAPictureAndALinkStandInOneBox()
    {
        var tip = RenderComponent<HelpTip>(p => p.Add(t => t.Text, new LocalizedString("Gain help", "Was dir das bringt.")).Add(t => t.Title, "Gain")
            .Add(t => t.Href, "/Pumbility").Add(t => t.Picture, "<img alt=\"SS\">"));

        Assert.Equal(["b", "span", "span", "a"], tip.Find(".pad").Children.Select(e => e.LocalName));
        Assert.Equal("Was dir das bringt.", tip.Find(".pad > span").TextContent);
        Assert.Single(tip.FindAll(".art > img"));
        Assert.Equal("/Pumbility", tip.Find("a").GetAttribute("href"));
    }

    private IRenderedComponent<HelpTip> In(MixEnum mix, HelpText text) => RenderComponent<HelpTip>(p => p.AddCascadingValue(mix).Add(t => t.Text, text));
}

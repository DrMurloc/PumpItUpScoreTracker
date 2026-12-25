using Bunit;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class DifficultyBubbleTests : ComponentTestBase
{
    [Theory]
    [InlineData(ChartType.Single, 22, "Single 22", "S22", "s")]
    [InlineData(ChartType.Double, 23, "Double 23", "D23", "d")]
    [InlineData(ChartType.HalfDouble, 8, "Half-Double 8", "HD8", "d")]
    [InlineData(ChartType.CoOp, 2, "Co-op, 2 players", "×2", "coop")]
    [InlineData(ChartType.SinglePerformance, 12, "Single Performance 12", "SP12", "s")]
    [Trait("Verifies", "GAMELIB-002")]
    public void ThePictureSaysItsLevelAndRightBehindItAreTheWordsForWhenItDoesNotLoad(ChartType type, int level, string aloud, string words, string circle)
    {
        var bubble = Draw(type, level);
        var (picture, instead) = (bubble.Find("img"), bubble.Find("img + [data-instead]"));

        Assert.Equal((aloud, aloud), (picture.GetAttribute("alt"), instead.GetAttribute("aria-label")));
        Assert.Equal((words, circle), (instead.TextContent, instead.GetAttribute("data-none")));
        Assert.Equal(("piu-bubble", picture.GetAttribute("style")), (instead.ClassName, instead.GetAttribute("style")));
    }

    [Fact]
    public void ALevelNobodyKnowsYetIsAQuestionMarkAndAsksForNoPicture()
    {
        var bubble = Draw(ChartType.Single, null);

        Assert.Empty(bubble.FindAll("img"));
        Assert.Equal(("S?", "Single, no level yet", "s"), (bubble.Find(".piu-bubble").TextContent, bubble.Find("[role=img]").GetAttribute("aria-label"), bubble.Find(".piu-bubble").GetAttribute("data-none")));
    }

    [Theory]
    [InlineData(LegacySlot.Crazy, "Crazy6", "crazy", "Crazy 6, Single")]
    [InlineData(LegacySlot.AnotherCrazy, "Another Crazy6", "crazy", "Another Crazy 6, Single")]
    [InlineData(LegacySlot.Another, "Another6", "another", "Another 6, Single")]
    public void AChartFromBeforeExceedIsALabelWithItsNameInThatNamesColor(LegacySlot slot, string words, string color, string aloud)
    {
        var label = RenderComponent<DifficultyBubble>(p => p.Add(b => b.Type, ChartType.Single).Add(b => b.Level, 6).Add(b => b.Slot, slot).Add(b => b.Mix, MixEnum.Extra)).Find(".piu-bubble");

        Assert.Equal((words, color, aloud, "span"), (label.TextContent, label.GetAttribute("data-slot"), label.GetAttribute("aria-label"), label.LocalName));
    }

    [Fact]
    public void AHalfDoubleWithoutAPictureAndACoOpWithALevelAreLabelsToo()
    {
        var half = RenderComponent<DifficultyBubble>(p => p.Add(b => b.Type, ChartType.HalfDouble).Add(b => b.Level, 8).Add(b => b.Mix, MixEnum.Zero)).Find(".piu-bubble");
        var crew = RenderComponent<DifficultyBubble>(p => p.Add(b => b.Type, ChartType.CoOp).Add(b => b.Level, 19).Add(b => b.Players, 2).Add(b => b.Mix, MixEnum.Fiesta2)).Find(".piu-bubble");

        Assert.Equal(("HD8", "hd", "Half-Double 8"), (half.TextContent, half.GetAttribute("data-slot"), half.GetAttribute("aria-label")));
        Assert.Equal(("Co-op ×219", "coop", "Co-op, 2 players, level 19"), (crew.TextContent, crew.GetAttribute("data-slot"), crew.GetAttribute("aria-label")));
    }

    [Fact]
    public void AChartBringsItsTypeItsLevelAndItsName()
    {
        Assert.Equal("Double 23", Of(SampleCharts.Odin).Find("img").GetAttribute("alt"));
        Assert.Equal("Crazy 23, Double", Of(SampleCharts.Odin with { Slot = LegacySlot.Crazy }).Find(".piu-bubble").GetAttribute("aria-label"));
        Assert.Equal("Co-op, 3 players, level 17", Of(SampleCharts.Odin with { Mix = MixEnum.Fiesta2, Type = ChartType.CoOp, Level = 17, PlayerCountOverride = 3 }).Find(".piu-bubble").GetAttribute("aria-label"));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, "Phoenix2/s22.png", null)]
    [InlineData(MixEnum.Phoenix, "Phoenix/s22.png", "--wide:1.177")]
    [InlineData(MixEnum.Rise, "Phoenix2/s22.png", null)]
    [InlineData(MixEnum.RiseArcade, "Phoenix2/s22.png", null)]
    [InlineData(MixEnum.XX, "difficulty/s22.png", "--wide:1")]
    public void EveryMixDrawsItsOwnSetInTheRoomThatFitsIt(MixEnum mix, string picture, string? room)
    {
        var drawn = RenderComponent<DifficultyBubble>(p => p.Add(b => b.Type, ChartType.Single).Add(b => b.Level, 22).Add(b => b.Mix, mix)).Find("img");

        Assert.EndsWith(picture, drawn.GetAttribute("src"));
        Assert.Equal(room, drawn.GetAttribute("style"));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, false, "rare")]
    [InlineData(MixEnum.Phoenix, false, null)]
    [InlineData(MixEnum.RiseArcade, false, null)]
    [InlineData(MixEnum.Phoenix2, true, null)]
    public void ItGlowsWhereTheMixHasHardmodeAndNeverWhenItIsOff(MixEnum mix, bool off, string? glow)
    {
        var drawn = RenderComponent<DifficultyBubble>(p => p.Add(b => b.Type, ChartType.Single).Add(b => b.Level, 22).Add(b => b.Mix, mix).Add(b => b.Glow, BubbleGlow.Rare).Add(b => b.Off, off)).Find("img");

        Assert.Equal((glow, off), (drawn.GetAttribute("data-glow"), drawn.HasAttribute("data-off")));
    }

    [Fact]
    public void AsALinkThePictureNamesItAndWhatIsOffLeadsNowhere()
    {
        var link = RenderComponent<DifficultyBubble>(p => p.Add(b => b.Chart, SampleCharts.Odin).Add(b => b.Mix, MixEnum.Phoenix2).Add(b => b.Href, "/Chart/1").Add(b => b.Size, ArtSize.Page).AddUnmatched("aria-current", "page"));
        var off = RenderComponent<DifficultyBubble>(p => p.Add(b => b.Chart, SampleCharts.Odin).Add(b => b.Mix, MixEnum.Phoenix2).Add(b => b.Href, "/Chart/1").Add(b => b.Off, true));

        Assert.Equal(("/Chart/1", "page", "--bubble:4rem"), (link.Find("a.piu-bubblelink").GetAttribute("href"), link.Find("a").GetAttribute("aria-current"), link.Find("a").GetAttribute("style")));
        Assert.Equal("Double 23", link.Find("a > img").GetAttribute("alt"));
        Assert.Empty(off.FindAll("a"));
    }

    private IRenderedComponent<DifficultyBubble> Draw(ChartType type, int? level) =>
        RenderComponent<DifficultyBubble>(p => p.Add(b => b.Type, type).Add(b => b.Level, level).Add(b => b.Mix, MixEnum.Phoenix2));

    private IRenderedComponent<DifficultyBubble> Of(Chart chart) => RenderComponent<DifficultyBubble>(p => p.Add(b => b.Chart, chart).Add(b => b.Mix, chart.Mix));
}

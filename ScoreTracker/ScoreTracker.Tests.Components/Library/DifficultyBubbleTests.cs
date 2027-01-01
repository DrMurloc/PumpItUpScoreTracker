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

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, "Double6")]
    public void AnOldLevelWithoutANameCanBeALabelWithItsType(bool namesItsType, string? says)
    {
        var bubble = RenderComponent<DifficultyBubble>(p => p.Add(b => b.Chart, SampleTrails.BeatOfTheWar.Chart with { Type = ChartType.Double, Level = 6, Slot = null }).Add(b => b.Mix, MixEnum.Prex3).Add(b => b.NamesItsType, namesItsType));

        Assert.Equal(says, bubble.FindAll(".piu-bubble[data-slot=neutral]").SingleOrDefault()?.TextContent);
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
    [Trait("Verifies", "HMLIST-010")]
    [InlineData(MixEnum.Phoenix2, false, "rare")]
    [InlineData(MixEnum.Phoenix, false, null)]
    [InlineData(MixEnum.RiseArcade, false, null)]
    [InlineData(MixEnum.Phoenix2, true, "rare")]
    public void AChartsGlowsWhereTheMixHasHardmodeAlsoWhenItIsOff(MixEnum mix, bool off, string? glow)
    {
        var drawn = RenderComponent<DifficultyBubble>(p => p.AddCascadingValue<IBubbleGlows>(GlowingCharts.Only(SampleCharts.See.Id, BubbleGlow.Rare)).Add(b => b.Chart, SampleCharts.See).Add(b => b.Mix, mix).Add(b => b.Off, off)).Find("img");

        Assert.Equal((glow, off), (drawn.GetAttribute("data-glow"), drawn.HasAttribute("data-off")));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-010")]
    public void ItsTipSaysWhyItGlowsAndOneThatDoesNotHasNone()
    {
        Assert.Equal("Almost nobody holds this in a PUMBILITY top 50 — one of this week's Hardmode charts.", TipOf(BubbleGlow.Rare));
        Assert.Equal("One of the most-held charts in this folder's PUMBILITY top 50s.", TipOf(BubbleGlow.Held));
        Assert.Null(TipOf(BubbleGlow.None));

        string? TipOf(BubbleGlow glow) => RenderComponent<DifficultyBubble>(p => p.AddCascadingValue<IBubbleGlows>(GlowingCharts.Only(SampleCharts.See.Id, glow)).Add(b => b.Chart, SampleCharts.See).Add(b => b.Mix, MixEnum.Phoenix2)).Find("img").GetAttribute("data-tip");
    }

    [Fact]
    [Trait("Verifies", "HMLIST-010")]
    public void EveryPartThatDrawsAChartLetsItsBubbleGlowWithoutBeingTold()
    {
        Renderer.SetRendererInfo(new Microsoft.AspNetCore.Components.RendererInfo("Server", true));
        var chart = SampleCharts.See;
        var item = new ChartItem(chart, MixEnum.Phoenix2);

        AssertGlows<ChartCard>(("Item", item));
        AssertGlows<ChartTile>(("Item", item));
        AssertGlows<ChartRow>(("Item", item));
        AssertGlows<ChartName>(("Chart", chart), ("Mix", MixEnum.Phoenix2));
        AssertGlows<OpenBoard>(("Chart", chart));
        AssertGlows<WeekDeck>(("Deck", "week"), ("Keys", new[] { new DeckKey("s22", chart) }), ("Open", "s22"), ("Mix", MixEnum.Phoenix2));
        AssertGlows<WeekDeck>(("Deck", "week"), ("Keys", new[] { new DeckKey("s22", chart) }), ("Open", "s22"), ("Mix", MixEnum.Phoenix2), ("Size", DeckSize.Ladder));
        AssertGlows<TitleLadder>(("Name", "GIMMICK"), ("Steps", new[] { new TitleStep("Lv.1", StepState.Working) { Chart = chart } }), ("Mix", MixEnum.Phoenix2));
        AssertGlows<NewsRow>(("Player", SamplePlayers.Twistr), ("At", SampleOpenBoard.Week[1].At), ("Entries", new[] { new NewsEntry(chart, SampleOpenBoard.Week[1].Score, "#") { Place = 2, Of = 12 } }));

        void AssertGlows<T>(params (string Name, object Value)[] settings) where T : Microsoft.AspNetCore.Components.IComponent
        {
            var drawn = Render(builder =>
            {
                builder.OpenComponent<Microsoft.AspNetCore.Components.CascadingValue<IBubbleGlows>>(0);
                builder.AddComponentParameter(1, "Value", GlowingCharts.Only(chart.Id, BubbleGlow.Rare));
                builder.AddComponentParameter(2, "ChildContent", (Microsoft.AspNetCore.Components.RenderFragment)(inside =>
                {
                    inside.OpenComponent<T>(0);
                    foreach (var (name, value) in settings) inside.AddComponentParameter(1, name, value);
                    inside.CloseComponent();
                }));
                builder.CloseComponent();
            });
            Assert.True(drawn.FindAll("img.piu-bubble").Count > 0 && drawn.FindAll("img.piu-bubble").All(bubble => bubble.GetAttribute("data-glow") == "rare"), typeof(T).Name);
        }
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

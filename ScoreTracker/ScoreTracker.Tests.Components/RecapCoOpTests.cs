using AngleSharp.Dom;
using Bunit;
using ScoreTracker.Recaps.Contracts;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapCoOpTests : RecapTestBase
{
    private static readonly RecapShared Shared = new(1_146)
    {
        CoOpsByPlayers = new Dictionary<int, int> { [2] = 115, [3] = 22, [4] = 6, [5] = 1 },
        CoOpTitleHolders = [128, 61, 42, 36, 30, 26, 20, 16, 15, 13, 9, 6, 5]
    };

    private IElement DrawCoOps(CoOpSlide slide, RecapShared? shared = null)
    {
        return Draw(Seen(SeenBy(DeckOf() with { CoOps = slide }, true) with { Shared = shared ?? Shared })).Find(".coop");
    }

    [Fact]
    [Trait("Verifies", "Y26-010")]
    public void BeforeTheFirstTitleItIsTheCoOpsPassedAndThePointsToGo()
    {
        var slide = DrawCoOps(new CoOpSlide(new Dictionary<int, int> { [2] = 5 }) { Rating = 640 });

        Assert.Equal("Five co-ops passed", string.Join(' ', slide.QuerySelectorAll("h2 .label").Select(label => label.GetAttribute("aria-label"))));
        Assert.Equal(new[] { "Phoenix 2 has 144.", "The first [CO-OP] title is 360 points away." }, slide.QuerySelectorAll(".tx p").Select(Words));
        Assert.Equal(new[] { "5 of 115", "0 of 22", "0 of 6", "0 of 1" }, slide.QuerySelectorAll(".by li").Select(Words));
        Assert.Null(slide.QuerySelector(".lad .me:not(.fig)"));
        Assert.Equal("LV.1128", Words(slide.QuerySelector(".lad .nx")!));
    }

    [Theory]
    [InlineData(null, "Phoenix 2 has 151.")]
    [InlineData(1, "Passed five of Phoenix 2’s 151 co-ops.")]
    [Trait("Verifies", "Y26-010")]
    public void HowManyCoOpsThereAreIsCountedAndNotWrittenDown(int? rung, string says)
    {
        var slide = DrawCoOps(new CoOpSlide(new Dictionary<int, int> { [2] = 5 }) { Rung = rung },
            Shared with { CoOpsByPlayers = new Dictionary<int, int> { [2] = 120, [3] = 24, [4] = 6, [5] = 1 } });

        Assert.Equal(says, Words(slide.QuerySelector(".why")!));
        Assert.Equal("5 of 120", Words(slide.QuerySelector(".by li")!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    [Trait("Verifies", "Y26-010")]
    public void WhereNobodyHasCountedThemTheSentenceIsLeftOut(int? rung)
    {
        Assert.Null(DrawCoOps(new CoOpSlide(new Dictionary<int, int> { [2] = 5 }) { Rung = rung }, new RecapShared(1_146))
            .QuerySelector(".why"));
    }

    [Fact]
    [Trait("Verifies", "Y26-010")]
    public void PointsToGoAreCutDownToAWholeNumber()
    {
        Assert.Equal("The first [CO-OP] title is 51 points away.",
            Words(DrawCoOps(new CoOpSlide(new Dictionary<int, int> { [2] = 5 }) { Rating = 948.4 }).QuerySelector(".far")!));
    }

    [Fact]
    [Trait("Verifies", "Y26-010")]
    public void WithoutARatingTheyAreLeftOut()
    {
        Assert.Null(DrawCoOps(new CoOpSlide(new Dictionary<int, int> { [2] = 5 })).QuerySelector(".far"));
    }

    [Fact]
    [Trait("Verifies", "Y26-010")]
    public void TheFirstTitleComesWithHowManyHoldOne()
    {
        var slide = DrawCoOps(new CoOpSlide(new Dictionary<int, int> { [2] = 10, [5] = 1 }) { Rung = 1, Rating = 1_273 });

        Assert.Equal("[CO-OP] LV.1", string.Join(' ', slide.QuerySelectorAll("h2 .label").Select(label => label.GetAttribute("aria-label"))));
        Assert.Equal(new[] { "Passed 11 of Phoenix 2’s 144 co-ops.", "128 players here have a [CO-OP] title." },
            slide.QuerySelectorAll(".tx p").Select(Words));
        Assert.Equal(("LV.1128", "LV.261"), (Words(slide.QuerySelector(".lad li.me")!), Words(slide.QuerySelector(".lad .nx")!)));
    }

    [Fact]
    [Trait("Verifies", "Y26-010")]
    public void AHigherOneComesWithHowManyGotThatFarAndTheWholeLadder()
    {
        var slide = DrawCoOps(new CoOpSlide(new Dictionary<int, int> { [2] = 110, [3] = 22, [4] = 6, [5] = 1 }) { Rung = 13, Rating = 16_356 });

        Assert.Equal("[CO-OP] MASTER", string.Join(' ', slide.QuerySelectorAll("h2 .label").Select(label => label.GetAttribute("aria-label"))));
        Assert.Equal("Five of the 128 players here with a [CO-OP] title made it this far.", Words(slide.QuerySelector(".far")!));
        var rungs = slide.QuerySelectorAll(".lad li");
        Assert.Equal((13, "MASTER5", "LV.1128"), (rungs.Length, Words(rungs[0]), Words(rungs[12])));
        Assert.Equal(12, slide.QuerySelectorAll(".lad li.on").Length);
        Assert.Null(slide.QuerySelector(".lad .nx"));
    }
}

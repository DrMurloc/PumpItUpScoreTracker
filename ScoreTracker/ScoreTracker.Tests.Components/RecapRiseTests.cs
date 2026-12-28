using AngleSharp.Dom;
using Bunit;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapRiseTests : RecapTestBase
{
    private static readonly Chart Vector = ChartOf("Vector", ChartType.Double, 22);
    private static readonly Chart OnlyOnPhoenix = ChartOn(MixEnum.Phoenix, "Conflict", ChartType.Double, 21);
    private static readonly Chart DizzyDance = ChartOn(MixEnum.Rise, "Dizzy Dance", ChartType.HalfDouble, 23);
    private static readonly Chart InTheArcade = ChartOn(MixEnum.RiseArcade, "Slam", ChartType.Single, 18);

    private static readonly RiseSlide Slide = new(69, 1, new ScoreOnRise(DizzyDance.Id, MixEnum.Rise, 912_345));

    private static BothWays Won(int feet, int hands, int ties = 0)
    {
        return new BothWays(feet + hands + ties, feet, hands, [new FeetAndHands(Vector.Id, 990_000, 912_000)],
            [new FeetAndHands(OnlyOnPhoenix.Id, 850_000, 960_000)]);
    }

    private IRenderedComponent<Web.Components.Recaps.Year2026.Deck> DrawRise(RiseSlide slide)
    {
        return Draw(Seen(SeenBy(DeckOf() with { Rise = slide }, true), Vector, OnlyOnPhoenix, DizzyDance, InTheArcade));
    }

    private static string[] LinesOf(IElement slide)
    {
        return slide.QuerySelectorAll(".tx p").Select(Words).ToArray();
    }

    [Fact]
    [Trait("Verifies", "Y26-011")]
    public void TheFeetWonAndTheirWidestWinIsTold()
    {
        var slide = DrawRise(Slide with { PlayedBothWays = Won(7, 4, 2), TopScores = 12 }).Find(".rise");

        Assert.Equal("Your feet won.", Words(slide.QuerySelector("h2")!));
        Assert.Equal(new[]
        {
            "Feet 7, hands 4, on 13 charts played both ways. Two ties.", "By the most on Vector D22: 990,000 to 912,000.",
            "Nobody here beats you on 12 Rise charts."
        }, LinesOf(slide));
        Assert.Equal(new[] { "feet", "hands" }, slide.QuerySelectorAll(".st").Select(step => step.ClassList.Last()));
    }

    [Fact]
    [Trait("Verifies", "Y26-011")]
    public void TheHandsWonAndAChartPhoenix2DoesNotHaveKeepsPhoenixsLevel()
    {
        var slide = DrawRise(Slide with { PlayedBothWays = Won(2, 9, 1) }).Find(".rise");

        Assert.Equal("Your hands won.", Words(slide.QuerySelector("h2")!));
        Assert.Equal(new[]
        {
            "Hands 9, feet 2, on 12 charts played both ways. One tie.", "By the most on Conflict D21: 960,000 to 850,000.",
            "69 charts on Rise so far."
        }, LinesOf(slide));
        Assert.Equal(new[] { "hands", "feet" }, slide.QuerySelectorAll(".st").Select(step => step.ClassList.Last()));
    }

    [Fact]
    [Trait("Verifies", "Y26-011")]
    public void FourEachIsTooCloseToCallAndNamesNoChart()
    {
        var slide = DrawRise(Slide with { PlayedBothWays = Won(4, 4) }).Find(".rise");

        Assert.Equal("Too close to call.", Words(slide.QuerySelector("h2")!));
        Assert.Equal(new[] { "Feet 4, hands 4, on 8 charts played both ways.", "69 charts on Rise so far." }, LinesOf(slide));
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 1)]
    [Trait("Verifies", "Y26-011")]
    public void HowManyTheyPassedIsLeftOutWhereAnotherSlideSaysIt(bool isToldElsewhere, int told)
    {
        var slide = DrawRise(Slide with { PlayedBothWays = Won(4, 4), PassedChartsAreToldElsewhere = isToldElsewhere });

        Assert.Equal(told, LinesOf(slide.Find(".rise")).Count(line => line.EndsWith("on Rise so far.")));
    }

    [Fact]
    [Trait("Verifies", "Y26-011")]
    public void SeveralTopScoresAreCounted()
    {
        var slide = DrawRise(Slide with { TopScores = 41, PlayedBothWays = Won(1, 1) }).Find(".rise");

        Assert.Equal("Top score here on 41 charts.", Words(slide.QuerySelector("h2")!));
        Assert.Equal(new[] { "On Rise, nobody on PIU Scores has a better one.", "69 charts on Rise so far." }, LinesOf(slide));
        Assert.Equal(new[] { "1st", "2nd" }, slide.QuerySelectorAll(".fr").SelectMany(LabelsIn));
    }

    [Fact]
    [Trait("Verifies", "Y26-011")]
    public void TheOnlyTopScoreGoesByItsChartOfTheModeItWasPlayedIn()
    {
        var slide = DrawRise(Slide with
        {
            TopScores = 1, HardestTopScores = [new TopScore(new ScoreOnRise(InTheArcade.Id, MixEnum.RiseArcade, 998_877), 4)]
        }).Find(".rise");

        Assert.Equal("Top score here on Slam S18.", Words(slide.QuerySelector("h2")!));
        Assert.Equal("998,877. On Rise, nobody on PIU Scores has a better one.", LinesOf(slide)[0]);
        Assert.NotNull(slide.QuerySelector(".st.rgt .pic"));
    }

    [Fact]
    [Trait("Verifies", "Y26-011")]
    public void WithNeitherItIsHowFarTheyGotWithTheShoesOff()
    {
        var slide = DrawRise(Slide).Find(".rise");

        Assert.Equal("Shoes off.", Words(slide.QuerySelector("h2")!));
        Assert.Equal(new[] { "69 charts passed on Rise.", "The hardest: Dizzy Dance HD23, 912,345." }, LinesOf(slide));
    }

    [Fact]
    [Trait("Verifies", "Y26-011")]
    public void ItsChartsGoneFromTheCatalogTheSlideStillStands()
    {
        var gone = Guid.NewGuid();
        var slide = Draw(Seen(DeckOf() with
        {
            Rise = Slide with
            {
                Hardest = new ScoreOnRise(gone, MixEnum.Rise, 1), TopScores = 1,
                HardestTopScores = [new TopScore(new ScoreOnRise(gone, MixEnum.Rise, 1), 4)]
            }
        }, true));

        Assert.Equal("Shoes off.", Words(slide.Find(".rise h2")));
        Assert.Equal(new[] { "69 charts passed on Rise." }, LinesOf(slide.Find(".rise")));
        Assert.Empty(Behind(slide, "sh-rise").QuerySelectorAll(".pic"));
    }

    [Fact]
    [Trait("Verifies", "Y26-012")]
    public void BehindItTheWinningSideComesFirstWithItsWidestWinOnTop()
    {
        var page = Behind(DrawRise(Slide with
        {
            TopScores = 30, HardestTopScores = [new TopScore(new ScoreOnRise(DizzyDance.Id, MixEnum.Rise, 1_000_000), 12)],
            PlayedBothWays = new BothWays(12, 3, 8,
                [new FeetAndHands(Vector.Id, 990_000, 912_000)],
                [new FeetAndHands(OnlyOnPhoenix.Id, 850_000, 960_000), new FeetAndHands(Vector.Id, 880_000, 905_000)])
        }), "sh-rise");

        Assert.Equal("You on Rise", Words(page.QuerySelector("h2")!));
        Assert.Equal(new[] { "8", "3" }, page.QuerySelectorAll(".sd").SelectMany(LabelsIn));
        Assert.Equal("12 charts played both ways One tie", Words(page.QuerySelector(".bo > p")!));
        Assert.Equal("Conflict D21", Words(page.QuerySelector(".he .tt")!));
        Assert.Equal(new[] { "850,000", "960,000" }, LabelsIn(page.QuerySelector(".he .du")!));
        Assert.Equal("Hands by 110,000.", Words(page.QuerySelector(".he small")!));
        Assert.Equal(new[] { "Your hands won 8", "Your feet won 3", "30 top scores here" }, page.QuerySelectorAll("h3").Select(Words));
        Assert.Equal(new[] { "Vector", "Vector", "Dizzy Dance" }, page.QuerySelectorAll(".ls li p").Select(Words));
        Assert.Equal(new[] { "and 6 more", "and 2 more", "and 29 more" }, page.QuerySelectorAll(".mo").Select(Words));
        Assert.Equal("12 others played it.", Words(page.QuerySelectorAll(".ls li small").Last()));
        Assert.Equal(new[] { "69", "1" }, page.QuerySelectorAll(".th .nm").SelectMany(LabelsIn));
        Assert.Equal("The hardest: Dizzy Dance HD23, 912,345.", Words(page.QuerySelector(".hd")!));
    }

    [Fact]
    [Trait("Verifies", "Y26-012")]
    [Trait("Verifies", "DECK-030")]
    public void AListShowsTwentyFourChartsAndOpensTheRestInItsPlace()
    {
        var won = Enumerable.Range(0, 130).Select(_ => new FeetAndHands(Vector.Id, 850_000, 960_000)).ToArray();
        var lost = Enumerable.Range(0, 2).Select(_ => new FeetAndHands(OnlyOnPhoenix.Id, 990_000, 912_000)).ToArray();
        var seen = SeenBy(DeckOf() with { Rise = Slide with { PlayedBothWays = new BothWays(132, 2, 130, lost, won) } }, true);

        var short_ = Behind(Draw(Seen(seen, Vector, OnlyOnPhoenix, DizzyDance)), "sh-rise").QuerySelectorAll("[data-list]");
        var whole = Behind(AskFor("sh-rise", seen, Vector, OnlyOnPhoenix, DizzyDance), "sh-rise").QuerySelectorAll("[data-list]");

        Assert.Equal([23, 2], short_.Select(list => list.QuerySelectorAll("li").Length));
        Assert.Equal(("and 106 more", "sh-rise"), (Words(short_[0].QuerySelector("button.mo")!), short_[0].QuerySelector("button.mo")!.GetAttribute("data-whole")));
        Assert.Null(short_[1].QuerySelector(".mo"));
        Assert.Equal([129, 2], whole.Select(list => list.QuerySelectorAll("li").Length));
        Assert.All(whole, list => Assert.Null(list.QuerySelector(".mo")));
        Assert.Equal([23, -1], whole.Select(list => list.QuerySelectorAll("li").ToList().FindIndex(chart => chart.Matches("[data-came][tabindex='-1']"))));
    }

    [Fact]
    [Trait("Verifies", "Y26-012")]
    public void WithoutAnyOfItThePageHasTheHardestChartAndTheCounts()
    {
        var page = Behind(DrawRise(Slide with { PerfectGames = 0 }), "sh-rise");

        Assert.Equal("Dizzy Dance HD23", Words(page.QuerySelector(".he .tt")!));
        Assert.Equal("Your hardest one on Rise.", Words(page.QuerySelector(".he small")!));
        Assert.Empty(page.QuerySelectorAll("h3, .hd"));
        Assert.Equal(new[] { "69" }, page.QuerySelectorAll(".th .nm").SelectMany(LabelsIn));
    }
}

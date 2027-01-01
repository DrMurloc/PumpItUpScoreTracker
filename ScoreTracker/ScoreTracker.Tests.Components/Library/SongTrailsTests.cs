using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;

namespace ScoreTracker.Tests.Components.Library;

public sealed class SongTrailsTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "MIXKIT-002")]
    public void EachChartOfTheMixInViewHasARowAndWhatOneMixAloneHadStandsBelowAsABubble()
    {
        var song = Draw(SampleTrails.Passacaglia);

        Assert.Equal("On Phoenix 2 10", song.Find("h3").TextContent);
        Assert.Equal(["4", "8", "12", "17", "19", "15", "18", "22", "23", "25"], song.FindAll(".chart").Select(row => LevelOf(row.QuerySelector(".who")!)));
        Assert.Equal([("Only on Infinity", 11), ("Only on Fiesta 2", 1), ("Only on Rise", 4)], song.FindAll(".alone").Select(mix => (mix.QuerySelector("h3")!.TextContent, mix.QuerySelectorAll(".one").Length)));
        Assert.Equal(["Fiesta 2", "Prime", "Prime 2", "XX", "Phoenix", "Phoenix 2", "Rise", "Rise Arcade"], song.FindAll(".heads b").Select(mix => mix.TextContent));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-002")]
    public void TheOnesTheMixInViewDoesNotHaveComeAfterAndTheMixesBesideTheMainLineBehindIt()
    {
        var song = Draw(SampleTrails.Slam);

        Assert.Equal(["On Phoenix 2 9", "Not on Phoenix 2 1", "Only on Infinity"], song.FindAll("h3").Select(words => words.TextContent));
        Assert.Equal(["Perfect", "Infinity"], new[] { song.FindAll(".heads b")[0], song.FindAll(".heads b")[^1] }.Select(mix => mix.TextContent));
        Assert.Equal(["Rebirth"], song.FindAll(".heads [data-none] b").Select(mix => mix.TextContent));
        Assert.Equal("Phoenix 2", song.Find(".heads [data-now] b").TextContent);
        Assert.Equal("2026", song.Find(".heads [data-now] small").TextContent);
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-002")]
    public void ARowDrawsItsLevelsWithYourBestOnEachMix()
    {
        var song = Draw([SampleTrails.SlamS18]);

        Assert.Equal(["12", "15 up", "16 up", "18 up", "17 down", "18 up", "17"], song.FindAll(".lv").Select(level => $"{level.TextContent} {level.GetAttribute("data-way")}".Trim()));
        Assert.Equal(["broken", "passed", "passed", "passed", "passed"], song.FindAll(".c[data-best]").Select(best => best.GetAttribute("data-best")));
        Assert.Equal(["965,880", "978,340"], song.FindAll(".me .full").Select(best => best.TextContent));
        Assert.Equal(["965k", "978k"], song.FindAll(".me .brief").Select(best => best.TextContent));
        Assert.Equal("Single 18, steps by ANDAMIRO. First on Extra as Single 4. 12 on Exceed, 15 on Exceed 2, 16 on NX, 18 on NX2, 17 on NXA, 18 on XX. Your best: B, broken, on Exceed 2, A on NXA, S on Prime 2, 965,880 on Phoenix, 978,340 on Phoenix 2",
            song.Find(".hit").TextContent);
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-002")]
    public async Task APressOnARowHandsThePageItsChart()
    {
        Chart? opened = null;
        var song = RenderComponent<SongTrails>(p => p.Add(s => s.Charts, SampleTrails.Passacaglia).Add(s => s.Mix, Phoenix2).Add(s => s.OnOpen, EventCallback.Factory.Create<Chart>(this, chart => opened = chart)));
        var link = Draw(SampleTrails.Passacaglia).Find(".chart > .hit");

        await song.FindAll(".chart > .hit")[5].ClickAsync(new MouseEventArgs());

        Assert.Equal(SampleTrails.Passacaglia[5].Chart, opened);
        Assert.Equal("/Charts/phoenix-2/passacaglia/s4", link.GetAttribute("href"));
        Assert.All(song.FindAll(".chart"), row => Assert.Single(row.QuerySelectorAll("a, button")));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-005")]
    public void ALevelFromBeforeExceedIsALabelInAPartOfItsOwn()
    {
        var song = Draw([SampleTrails.SlamS18, SampleTrails.Slam[5]]);
        var gone = Draw([Trails.Of("Will-O-The-Wisp", ChartType.Double, (Premiere2, Prex3, 6, null))]);

        Assert.Equal(["Single 4", "Single 9", "Crazy 9", "Double 6", "Freestyle 6"], song.FindAll(".was:not(.once) .then").Select(name => name.TextContent));
        Assert.Equal(["Crazy 9", "Freestyle 6"], song.FindAll(".once .then").Select(name => name.TextContent));
        Assert.Empty(song.FindAll(".was .step, .was .lv"));
        Assert.All(song.FindAll(".chart"), row => Assert.False(row.QuerySelector(".c:not(.was) > .lv")!.HasAttribute("data-way")));
        Assert.Equal(("neutral", "Double6"), (gone.Find(".who > .piu-bubble").GetAttribute("data-slot"), gone.Find(".who > .piu-bubble").TextContent));
        Assert.Empty(gone.FindAll(".who > img"));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-005")]
    public void AnOldLevelsNameStaysBesideTheStepArtistWhereASongBeganOnOneOfTheLastMixesBeforeExceed()
    {
        var bee = Draw([Trails.Of("Bee", ChartType.Double, (Premiere3, Premiere3, 8, null), (Prex3, Prex3, 9, LegacySlot.Freestyle), (Exceed, Phoenix2, 9, null)), Trails.Of("Bee", ChartType.HalfDouble, (Premiere3, Prex3, 8, null), (Infinity, Infinity, 8, null))]);
        var winter = Draw([Trails.Of("Winter", ChartType.Double, (Premiere, Prex2, 8, null), (Premiere3, Prex3, 8, LegacySlot.Freestyle), (Exceed, Phoenix2, 9, null))]);

        Assert.Equal(["Double 8, from its left edge", "Freestyle 9, to its right edge, raised", "Half-Double 8, from its left edge"], bee.FindAll(".was:not(.once) > .then").Select(Placed));
        Assert.Contains("--places:minmax(1.875rem,.6fr) minmax(1.875rem,.6fr) 1rem ", bee.Find(".piu-songtrails").GetAttribute("style"));
        Assert.Equal(["Double 8, from its left edge", "Freestyle 8, to its right edge, raised"], winter.FindAll(".was:not(.once) > .then").Select(Placed));

        static string Placed(IElement name) => $"{name.TextContent}, {(name.HasAttribute("data-end") ? "to its right edge" : "from its left edge")}{(name.HasAttribute("data-up") ? ", raised" : "")}";
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-002")]
    public void OnAPhoneTwoScoresSideBySideStayTwoNumbersOnASongAsOldAsSlam()
    {
        var slam = RenderComponent<SongTrails>(p => p.Add(s => s.Charts, [SampleTrails.SlamS18]).Add(s => s.Mix, XX)).Find(".piu-songtrails");
        var passacaglia = Draw(SampleTrails.Passacaglia).Find(".piu-songtrails");

        Assert.True(slam.HasAttribute("data-many"));
        Assert.Equal(["k", "k"], slam.QuerySelectorAll(".me > .brief > span").Select(thousands => thousands.TextContent));
        Assert.EndsWith("minmax(0,1fr) minmax(0,1.5fr) minmax(0,1.5fr) .375rem 1.25rem", slam.GetAttribute("style"));
        Assert.False(passacaglia.HasAttribute("data-many"));
        Assert.DoesNotContain("1.5fr", passacaglia.GetAttribute("style")!.Split("--few-places:")[1]);
    }

    private IRenderedComponent<SongTrails> Draw(IReadOnlyList<ChartTrail> charts) =>
        RenderComponent<SongTrails>(p => p.Add(s => s.Charts, charts).Add(s => s.Mix, Phoenix2).Add(s => s.Years, SampleTrails.Years));

    private static string LevelOf(IElement who) => who.QuerySelector("img")!.GetAttribute("src")!.Split('/')[^1].Trim('s', 'd', '.', 'p', 'n', 'g');
}

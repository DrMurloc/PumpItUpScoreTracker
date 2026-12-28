using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using ScoreTracker.Components;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web;
using ScoreTracker.Web.Components.SessionsPage;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class BuiltPicturesTests : BuiltOnTestBase
{
    private const ChartType S = ChartType.Single;
    private const ChartType D = ChartType.Double;

    private BuiltPictures Pictures => new(Services.GetRequiredService<IStringLocalizer<App>>(), Nights.Skyline);

    private DrawnClimb Climb => Pictures.ClimbOf(Read().Cards[0])!;

    private IRenderedComponent<SessionsBuiltCard> Drawn()
    {
        var (cards, _, _, _, session) = Read();
        return RenderComponent<SessionsBuiltCard>(p => p.Add(c => c.Card, cards[0]).Add(c => c.Skyline, Nights.Skyline).Add(c => c.Session, session).Add(c => c.IsLarge, true));
    }

    private Guid ANightOf(string title, double from, double to)
    {
        Completed(Nights.Night(At(8, 5), Nights.New(D, 20, 5)), "[D] ADVANCED LV.8");
        var night = Nights.Night(At(8, 9), Nights.New(D, 20));
        Doubles(night, from, to);
        Completed(night, title);
        return night;
    }

    [Fact]
    [Trait("Verifies", "BUILTON-005")]
    public void ATitlesWayUpBeginsAtTheRungBelowAndDoesNotSayItsNameAgain()
    {
        ANightOf("[D] ADVANCED LV.9", 17_350, 17_420);

        Assert.Equal((17_100d, 17_420d), (Climb.Low, Climb.High));
        Assert.Equal([new BarMark("LV.9, 17,400", 17_400)], Climb.Marks);
        Assert.Equal([new ClimbStep(17_350, 17_350), new ClimbStep(17_350, 17_420)], Climb.Steps);
        Assert.Equal("Doubles PUMBILITY, session by session since 5 Aug", Climb.Label);
        Assert.Equal(["5 Aug to Sun 9 Aug", ""], Drawn().FindAll(".ends > span").Select(end => end.TextContent));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-005")]
    public void ATitleWhosePumbilityWasNeverRecordedIsABarOnItsWayToTheNext()
    {
        Completed(Nights.Night(At(8, 9), Again()), "[D] ADVANCED LV.9");
        Completed(Nights.Night(At(8, 19), Again()), "[S] ADVANCED LV.9");

        var bar = Drawn();

        Assert.Equal(("LV.10, 17,250", 1), (bar.Find(".piu-climb[data-one] b").TextContent, bar.FindAll(".piu-climb i").Count));
        Assert.Empty(bar.FindAll(".ends"));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-004")]
    public void AChartsWayUpHasTheGradesItPassedAndTheNextOne()
    {
        var chart = Chart(S, 17, "Falling Stars");
        Nights.Night(At(8, 1), New(chart).Scoring(957_622));
        Nights.Night(At(8, 9), Better(chart).Scoring(964_100, 957_622));

        Assert.Equal([new BarMark("AAA+, 960,000", 960_000), new BarMark("S, 970,000", 970_000)], Climb.Marks);
        Assert.Equal([new ClimbStep(952_439.6, 957_622), new ClimbStep(957_622, 964_100)], Climb.Steps);
        Assert.Equal("Score, session by session since 1 Aug", Climb.Label);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-008")]
    public void AFoldersWayUpGoesToTheNextPartOfAllItsCharts()
    {
        Nights.Night(At(8, 1), Nights.New(D, 20, 28));
        Nights.Night(At(8, 9), Nights.New(D, 20));
        Nights.Fill(D, 20, 131);

        Assert.Equal([new BarMark("20%", 27), new BarMark("40%", 53)], Climb.Marks);
        Assert.Equal((0, 55.65), (Climb.Low, Math.Round(Climb.High, 2)));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-008")]
    public void ATierItsSessionReachedIsNoHigherThanItsPassesWhenTheFolderHasGrownSince()
    {
        Nights.Night(At(8, 1), Nights.New(S, 18, 40));
        Folders(Nights.Night(At(8, 9), Nights.New(S, 18, 2)), "S18|20|AA|0|");
        Nights.Fill(S, 18, 214);

        Assert.Equal(["LARGE S18 is 20% passed | 2 more on top of 40. The first was on 1 Aug | 42 of 214 passed"], Cards());
        Assert.Equal([new BarMark("20%", 42)], Climb.Marks);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-001")]
    public void AChartsTriesSayTheirDayAndHowTheyWentTheLastEightOfThem()
    {
        var chart = Chart(S, 15, "Altale");
        Nights.Night(At(8, 1), [.. Nights.New(S, 20, 5), .. Enumerable.Repeat(Fail(chart), 6)]);
        Nights.Night(At(8, 9), Fail(chart).Told(row => row with { IsStageBroken = true, JudgedNotes = 342 }), Fail(chart).Told(row => row with { IsStageBroken = true, IsWalkOff = true, JudgedNotes = 51 }), Fail(chart).Scoring(902_416), New(chart).Scoring(969_025));

        var tries = Drawn().Find(".piu-tries");

        Assert.Equal(8, tries.QuerySelectorAll(".try").Length);
        Assert.EndsWith("9 Aug: Stage break, 38% in, 9 Aug: Walk off, 9 Aug: Broken at 902,416, 9 Aug: 969,025", tries.GetAttribute("aria-label"));
        Assert.Equal("large", tries.GetAttribute("data-size"));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-001")]
    public void AFolderNothingWasEverPassedInHasNoCard()
    {
        Nights.Night(At(8, 1), Nights.New(D, 20, 5));
        Folders(Nights.Night(At(8, 9), Nights.Broken(D, 26)), "D26|20|A|0|");

        Assert.Empty(Cards());
    }

    private Play[] Again() => [new(Nights.Chart(S, 10).Id, ScoreEventClassification.Played)];
}

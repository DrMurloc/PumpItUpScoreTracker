using Bunit;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ResultCardTests : ComponentTestBase
{
    private static readonly ScoreEntry Before = new(988_643, PhoenixPlate.MarvelousGame);
    private static readonly ScoreEntry Better = new(991_204, PhoenixPlate.SuperbGame);
    private static readonly GradeGoal Sss = new("SSS", 990_000) { Grade = PhoenixLetterGrade.SSS };
    private static readonly GradeGoal SssPlus = new("SSS+", 995_000) { Grade = PhoenixLetterGrade.SSSPlus, Greats = 9 };

    [Fact]
    [Trait("Verifies", "CHARTKIT-005")]
    public void ABetterScoreStandsBesideTheOneBeforeWithWhatItBrought()
    {
        var card = Draw(Better, Before, p => p.Add(c => c.Worth, 360.4).Add(c => c.Gain, 2.44).Add(c => c.Reached, Sss).Add(c => c.Next, SssPlus));

        Assert.Equal(("991,204", "988643"), (card.Find(".now .n").TextContent, card.Find(".now .n").GetAttribute("data-count-from")));
        Assert.Equal(["+2,561 was 988,643", "360 worth", "+2.4 PUMBILITY"], Gains(card));
        Assert.Equal(["What you aimed for", "SSS"], card.Find(".moment > .say").Children.Select(line => line.TextContent));
        Assert.Equal("9 Greats from SSS+", card.Find(".next").TextContent);
        Assert.Equal("Odin, Double 23. 991,204, SSS, Superb Game. +2,561 was 988,643. 360 worth. +2.4 PUMBILITY. What you aimed for: SSS", card.Find("article").GetAttribute("aria-label"));
    }

    [Fact]
    [Trait("Verifies", "CHARTKIT-005")]
    public void WhatThePageDoesNotHandOverIsNotThere()
    {
        var card = Draw(Better, null);

        Assert.Equal("991,204", card.Find(".now .n").TextContent);
        Assert.Empty(card.FindAll(".gains, .moment, .light, .end, .plain, [data-count-from]"));
    }

    [Fact]
    [Trait("Verifies", "CHARTKIT-005")]
    public void ABrokenRunIsNotCongratulatedWhateverThePageHandsOver()
    {
        var card = Draw(new ScoreEntry(991_204, ScoreResult.Broken), Before, p => p.Add(c => c.Worth, 360.4).Add(c => c.Gain, 2.4).Add(c => c.Reached, Sss).Add(c => c.Next, SssPlus));

        Assert.Equal("Replaced 988,643", card.Find(".plain").TextContent);
        Assert.Empty(card.FindAll(".gains, .moment, .light, .next, [data-count-from]"));
        Assert.Empty(Draw(new ScoreEntry(991_204, ScoreResult.Broken), new ScoreEntry(900_000, ScoreResult.Broken)).FindAll(".plain"));
    }

    [Fact]
    public void AFirstPerfectGameLeadsAndASecondDoesNot()
    {
        var perfect = new ScoreEntry(1_000_000);

        Assert.Equal("Perfect GameYour first on this chart", Draw(perfect, Before, p => p.Add(c => c.Reached, Sss)).Find(".moment > .say").TextContent);
        Assert.Single(Draw(perfect, null).FindAll(".moment"));
        Assert.Empty(Draw(perfect, perfect).FindAll(".moment"));
    }

    [Fact]
    public void APlayerWhoWasPassedIsNamed()
    {
        var words = Draw(Better, Before, p => p.Add(c => c.Reached, new GradeGoal("rival", 990_990) { Player = new PlayerCard("PEPPERJACK") })).Find(".words");

        Assert.Equal(("Past PEPPERJACK", "PEPPERJACK"), (words.TextContent, words.QuerySelector("[translate=no]")!.TextContent));
    }

    [Theory]
    [InlineData(984_576, PhoenixPlate.MarvelousGame, "Replaced 988,643")]
    [InlineData(988_643, PhoenixPlate.MarvelousGame, "Same as before. Nothing changed")]
    [InlineData(988_643, PhoenixPlate.SuperbGame, "Same score, now with Superb Game")]
    [InlineData(988_643, null, null)]
    public void OneThatIsNotBetterSaysWhatChanged(int number, PhoenixPlate? plate, string? words)
    {
        var card = Draw(new ScoreEntry(number, plate), Before, p => p.Add(c => c.Reached, Sss).Add(c => c.Gain, -2.44));

        Assert.Equal(words, card.FindAll(".plain").SingleOrDefault()?.TextContent);
        Assert.Equal(["−2.4 PUMBILITY"], Gains(card));
        Assert.Empty(card.FindAll(".moment"));
    }

    [Fact]
    public void ABrokenRunThatWasThereAlreadySaysThatNothingChanged()
    {
        var broken = new ScoreEntry(948_310, ScoreResult.Broken);

        Assert.Equal("Same as before. Nothing changed", Draw(broken, broken).Find(".plain").TextContent);
    }

    [Fact]
    [Trait("Verifies", "CHARTKIT-005")]
    public void APassWhoseScoreNobodyKnowsIsNothingToCompareWith()
    {
        var pass = Draw(Better, ScoreEntry.Passed, p => p.Add(c => c.Worth, 360.4).Add(c => c.Reached, Sss));

        Assert.Empty(pass.FindAll(".plain, [data-count-from]"));
        Assert.Equal(["360 worth"], Gains(pass));
        Assert.Equal("What you aimed forSSS", pass.Find(".moment > .say").TextContent);
        Assert.Empty(Draw(new ScoreEntry(948_310, ScoreResult.Broken), ScoreEntry.Passed).FindAll(".plain"));
    }

    [Fact]
    public void OnXxTheLetterDecidesAndThenTheNumber()
    {
        var before = new ScoreEntry(XXLetterGrade.A, 12_640_500);

        Assert.Equal(["SS was A"], Gains(OnXx(new ScoreEntry(XXLetterGrade.SS), before)));
        Assert.Equal(["+100 was 12,640,500"], Gains(OnXx(new ScoreEntry(XXLetterGrade.A, 12_640_600), before)));
        Assert.Equal("Replaced A", OnXx(new ScoreEntry(XXLetterGrade.B, 13_000_000), before).Find(".plain").TextContent);
        Assert.Equal("Replaced A", OnXx(new ScoreEntry(XXLetterGrade.A, isBroken: true), before).Find(".plain").TextContent);
        Assert.Equal("Passed", OnXx(new ScoreEntry(XXLetterGrade.A), null).Find(".plain").TextContent);
    }

    private static IEnumerable<string> Gains(IRenderedFragment card) => card.FindAll(".gains > div").Select(gain => $"{gain.QuerySelector("dd")!.TextContent} {gain.QuerySelector("dt")!.TextContent}");

    private IRenderedComponent<ResultCard> OnXx(ScoreEntry now, ScoreEntry? before) => Draw(now, before, mix: MixEnum.XX);

    private IRenderedComponent<ResultCard> Draw(ScoreEntry now, ScoreEntry? before, Action<ComponentParameterCollectionBuilder<ResultCard>>? more = null, MixEnum mix = MixEnum.Phoenix2) => RenderComponent<ResultCard>(p =>
    {
        p.Add(c => c.Chart, SampleCharts.Odin).Add(c => c.Mix, mix).Add(c => c.Now, now).Add(c => c.Before, before);
        more?.Invoke(p);
    });
}

using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class GradeGoalsTests : ComponentTestBase
{
    private const int Best = 988_643;

    private static readonly GradeGoal Sss = new("SSS", 990_000) { Grade = PhoenixLetterGrade.SSS, Greats = 4, Gain = 2.4m, Place = new(27, 96), Instead = new(Judgment.Miss, 2, 2) };
    private static readonly GradeGoal Rival = new("rival", 993_401) { Player = new PlayerCard("PEPPERJACK"), Mark = PlayerMark.Rival, Greats = 11 };
    private static readonly GradeGoal SssPlus = new("SSS+", 995_000) { Grade = PhoenixLetterGrade.SSSPlus, Greats = 15, Gain = 14.86m, Place = new(4, 96) };
    private static readonly GradeGoal Perfect = new("pg", 1_000_000) { Greats = 26 };

    public GradeGoalsTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "CHARTKIT-003")]
    public async Task APickMovesTheRowAndThePageHearsWhichOne()
    {
        var heard = new List<string>();
        var goals = Draw([Sss, SssPlus, Perfect], p => p.Add(g => g.Value, "SSS").Add(g => g.ValueChanged, EventCallback.Factory.Create<string>(this, heard.Add)));
        Assert.Equal([true, false, false], Picked(goals));

        await goals.FindAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = "SSS+" });

        Assert.Equal(["SSS+"], heard);
        Assert.Equal(3, goals.FindAll(".takes").Count);
        Assert.Equal("15 Greats from SSS+", goals.FindAll(".takes > .need")[1].TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "CHARTKIT-003")]
    public async Task TheOneThatIsLitAlreadyCanBePickedToo()
    {
        var heard = new List<string>();
        var goals = Draw([Sss, SssPlus], p => p.Add(g => g.Value, "SSS").Add(g => g.ValueChanged, EventCallback.Factory.Create<string>(this, heard.Add)));

        foreach (var at in new[] { 1, 0 }) await goals.FindAll("input")[at].ClickAsync(new MouseEventArgs());

        Assert.Equal(["SSS"], heard);
    }

    [Fact]
    [Trait("Verifies", "CHARTKIT-003")]
    public void ADashIsAGreatBetweenOneGoalAndTheNext()
    {
        var goals = Draw([Sss, Rival, SssPlus, Perfect]);

        Assert.Equal([4, 7, 4, 11], goals.FindAll(".dashes").Select(dashes => dashes.ChildElementCount));
        Assert.Empty(goals.FindAll(".piu-help"));
        Assert.Equal("grid-template-columns:minmax(3rem,4fr) minmax(3rem,7fr) minmax(3rem,4fr) minmax(3rem,11fr)", goals.Find(".road").GetAttribute("style"));
    }

    [Theory]
    [InlineData(34, 1)]
    [InlineData(35, 2)]
    [InlineData(68, 2)]
    [InlineData(69, 5)]
    [InlineData(220, 10)]
    [InlineData(1_800, 100)]
    [InlineData(40_000, 500)]
    [Trait("Verifies", "CHARTKIT-003")]
    public void WhenThereAreTooManyEachStandsForSeveralAndTheWordsSaySo(int greats, int each)
    {
        var goals = Draw([Perfect with { Greats = greats }]);

        Assert.Equal((int)Math.Round(greats / (double)each, MidpointRounding.AwayFromZero), goals.Find(".dashes").ChildElementCount);
        Assert.Equal(each == 1 ? [] : [$"Each dash is {each} Greats."], goals.FindAll(".piu-help").Select(help => help.TextContent.Trim()));
    }

    [Fact]
    public void WhatAGreatCostsAndWhatADashIsStandBehindOneMark()
    {
        var goals = Draw([Perfect with { Greats = 50 }], p => p.Add(g => g.Help, "A Great costs 440 points."));

        Assert.Equal("A Great costs 440 points. Each dash is 2 Greats.", goals.Find(".piu-help").TextContent.Trim());
    }

    [Fact]
    public void AfterAPassTheWordsSayWhatIsMissingAndWhatItBrings()
    {
        var takes = Draw([Sss, Rival with { Greats = 1 }, SssPlus, Perfect]).FindAll(".takes");

        Assert.Equal(["4 Greats", "1 Great", "15 Greats", "26 Greats"], takes.Select(each => each.QuerySelector(".need > b")!.TextContent));
        Assert.Equal(["4 Greats from SSS", "1 Great from PEPPERJACK", "15 Greats from SSS+", "26 Greats from a Perfect Game"], takes.Select(each => each.QuerySelector(".need")!.TextContent.Trim()));
        Assert.Equal("PEPPERJACK", takes[1].QuerySelector("[translate=no]")!.TextContent);
        Assert.Equal(["1,357 points, or your 2 Misses", "4,758 points", "6,357 points", "11,357 points"], takes.Select(each => each.QuerySelector(".more")!.TextContent));
        Assert.Equal(["+2.4 PUMBILITY", null, "+14 PUMBILITY", null], takes.Select(each => each.QuerySelector(".gives")?.TextContent));
        Assert.Equal(["#27 of 96", null, "#4 of 96", null], takes.Select(each => each.QuerySelector(".then")?.TextContent));
    }

    [Theory]
    [InlineData(Judgment.Miss, 1, 1, "1,357 points, or your one Miss")]
    [InlineData(Judgment.Miss, 2, 3, "1,357 points, or 2 of your 3 Misses")]
    [InlineData(Judgment.Good, 1, 1, "1,357 points, or your one Good")]
    [InlineData(Judgment.Good, 3, 3, "1,357 points, or your 3 Goods")]
    [InlineData(Judgment.Good, 1, 3, "1,357 points, or 1 of your 3 Goods")]
    public void OtherJudgmentsThatWouldDoAreNamed(Judgment of, int need, int have, string words)
    {
        Assert.Equal(words, Draw([Sss with { Instead = new(of, need, have) }]).Find(".more").TextContent);
    }

    [Fact]
    public void BeforeAPassTheySayWhatARunMayCost()
    {
        GradeGoal[] all = [Sss with { Greats = 1, Instead = null }, SssPlus with { Greats = 165 }];

        Assert.Equal(["Room for 1 Great at SSS", "Room for 165 Greats at SSS+"], Draw(all, best: null).FindAll(".need").Select(need => need.QuerySelector("b")!.ParentElement!.TextContent.Split("?")[0].Trim()));
        Assert.Equal(["990,000 or better", "995,000 or better"], Draw(all, best: null).FindAll(".more").Select(more => more.TextContent));
        Assert.Equal(["Half of 23 peers got 952,300 or better"], Draw(all, p => p.Add(g => g.Note, "Half of 23 peers got 952,300 or better"), null).FindAll(".more").Select(more => more.TextContent).Distinct());
    }

    [Fact]
    public void WithoutTheNumberOfNotesThePointsStandInPlaceOfTheGreats()
    {
        GradeGoal[] all = [Sss with { Greats = null }, SssPlus with { Greats = null }];
        var after = Draw(all);

        Assert.Equal(["1,357 to SSS (next grade)", "6,357 to SSS+ (next grade)"], after.FindAll(".need").Select(need => need.TextContent.Trim()));
        Assert.Equal([1, 1], after.FindAll(".dashes").Select(dashes => dashes.ChildElementCount));
        Assert.Empty(after.FindAll(".more, .piu-help"));
        Assert.Equal(["990,000 gets you SSS", "995,000 gets you SSS+"], Draw(all, best: null).FindAll(".need").Select(need => need.TextContent.Trim()));
    }

    [Fact]
    public void ThePageHasPickedNoneThenItIsTheFirstThatIsNotAPlayer()
    {
        Assert.Equal([false, true, false], Picked(Draw([Rival, SssPlus, Perfect])));
        Assert.Equal([false, true, false], Picked(Draw([Rival, SssPlus, Perfect], p => p.Add(g => g.Value, "gone"))));
    }

    [Fact]
    public void AFaceIsAPlayersAndEveryGoalHasItsNameForAScreenReader()
    {
        var goals = Draw([Sss, Rival, Perfect]);

        Assert.Equal(["SSS, 4 Greats", "PEPPERJACK, 11 Greats", "a Perfect Game, 26 Greats"], goals.FindAll("input").Select(input => input.GetAttribute("aria-label")));
        Assert.Equal((1, "rival"), (goals.FindAll(".stop .piu-face").Count, goals.FindAll(".stop")[1].GetAttribute("data-mark")));
        Assert.Equal(["piu-grade", "piu-plate"], goals.FindAll(".to > img").Select(art => art.ClassName));
    }

    [Fact]
    public void InJapaneseAPlayersNameTakesSan()
    {
        var was = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = new CultureInfo("ja-JP");
        try
        {
            Assert.Equal(["4 Greats from SSS", "11 Greats from PEPPERJACKさん"], Draw([Sss, Rival]).FindAll(".need").Select(need => need.TextContent.Trim()));
        }
        finally
        {
            CultureInfo.CurrentUICulture = was;
        }
    }

    private static IEnumerable<bool> Picked(IRenderedFragment goals) => goals.FindAll("input").Select(input => input.HasAttribute("data-on"));

    private IRenderedComponent<GradeGoals> Draw(IReadOnlyList<GradeGoal> goals, Action<ComponentParameterCollectionBuilder<GradeGoals>>? more = null, int? best = Best) => RenderComponent<GradeGoals>(p =>
    {
        p.Add(g => g.Goals, goals).Add(g => g.Mix, MixEnum.Phoenix2).Add(g => g.Best, best);
        more?.Invoke(p);
    });
}

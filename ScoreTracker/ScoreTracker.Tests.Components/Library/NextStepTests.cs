using Bunit;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class NextStepTests : ComponentTestBase
{
    public NextStepTests()
    {
        this.RenderStatic();
    }

    [Fact]
    public void ItSaysTheGapHowFarAndWhereBothEndsAre()
    {
        var next = Next(17388.67);

        Assert.Equal(("11.33 to go", "11.33"), (next.Find(".gap").TextContent.Trim(), next.Find(".gap b").TextContent));
        Assert.Equal(["[D] ADVANCED LV.8", "[D] ADVANCED LV.9"], next.FindAll(".ends > span").Select(end => end.TextContent));
        Assert.Equal(["17,100", "17,388.67 of 17,400"], next.FindAll(".note > span").Select(note => note.TextContent));
        Assert.Equal(("96", "11.33 to go"), (next.Find("[role=meter]").GetAttribute("aria-valuenow"), next.Find("[role=meter]").GetAttribute("aria-valuetext")));
    }

    [Fact]
    public void JustBeforeTheEndItNeverLooksDone()
    {
        Assert.Contains("--now:0.985", Next(17399.99).Find(".piu-gauge").GetAttribute("style"));
        Assert.Contains("--now:1;", Next(17400).Find(".piu-gauge").GetAttribute("style"));
    }

    [Theory]
    [InlineData("Any one of these gets you there", "+4.9", "+4.9")]
    [InlineData("These two together get you there", "+2.0", "+1.5")]
    [InlineData("These two get you closer", "+1.0", "+1.0")]
    [InlineData("This one gets you there", "+3.4")]
    [InlineData("This one gets you closer", "+3.3")]
    [InlineData("These three together get you there", "+1.0", "+1.0", "+1.4", "+9.0")]
    public void WhatTheChartsDoIsWorkedOutFromWhatEachBrings(string promise, params string[] brings)
    {
        var next = RenderComponent<NextStep>(p => p.Add(n => n.Reached, "LV.8").Add(n => n.Goal, "LV.9").Add(n => n.Value, 17396.6).Add(n => n.Low, 17100).Add(n => n.High, 17400).Add(n => n.Gap, "3.40 to go")
            .Add(n => n.Ways, brings.Select(value => SampleScores.On("Odin D23", MixEnum.Phoenix2) with { Value = value }).ToArray()).Add(n => n.Href, "#ways"));

        Assert.Equal(promise, next.Find(".ways > h3").TextContent);
        Assert.Equal(Math.Min(3, brings.Length), next.FindAll(".piu-chartrow").Count);
        Assert.Equal("See all the ways", next.Find("a.piu-link").TextContent.Trim());
    }

    [Theory]
    [InlineData(null, null, "", "top", "ABYSS", "This is the highest level there is.")]
    [InlineData("PLATINUM MEMBER", null, "Play 500 charts.", "words", "PLATINUM MEMBER", "Play 500 charts.")]
    [InlineData("LV.9", 100d, "", "reached", "LV.9", null)]
    public void WithoutAScaleOrWithoutAGoalItSaysThatInWords(string? goal, double? high, string gap, string state, string big, string? words)
    {
        var next = RenderComponent<NextStep>(p => p.Add(n => n.Reached, "ABYSS").Add(n => n.Goal, goal).Add(n => n.Value, 120).Add(n => n.Low, 0).Add(n => n.High, high).Add(n => n.Gap, gap)
            .Add(n => n.Ways, [SampleScores.On("Odin D23", MixEnum.Phoenix2) with { Value = "+4.9" }]));

        Assert.Equal((state, big), (next.Find(".piu-next").GetAttribute("data-state"), next.Find(".gap").TextContent.Trim()));
        Assert.Equal(words, next.FindAll(".say").SingleOrDefault()?.TextContent);
        Assert.Equal(state == "reached" ? 1 : 0, next.FindAll(".piu-gauge").Count);
        Assert.Equal(state == "words" ? 1 : 0, next.FindAll(".ways").Count);
    }

    private IRenderedComponent<NextStep> Next(double value) => RenderComponent<NextStep>(p => p.Add(n => n.Reached, "[D] ADVANCED LV.8").Add(n => n.Goal, "[D] ADVANCED LV.9").Add(n => n.Value, value).Add(n => n.Low, 17100).Add(n => n.High, 17400).Add(n => n.Gap, "11.33 to go"));
}

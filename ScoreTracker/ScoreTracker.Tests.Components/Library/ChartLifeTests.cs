using Bunit;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ChartLifeTests : ComponentTestBase
{
    [Fact]
    public void WhatFollowsOnOneMixStandsUnderOneNameEachWithItsDayAndPatch()
    {
        var life = Draw(SampleCharts.IoliteSky, SampleLives.BackAgain);

        Assert.Equal(["Prime", "Prime 2", "Phoenix"], life.FindAll("dt").Select(mix => mix.TextContent));
        Assert.Equal([1, 1, 2], life.FindAll("dl > div").Select(mix => mix.QuerySelectorAll("dd").Length));
        Assert.Equal(["28 Nov 2016", "4 Jul 2023, v1.00.0", "27 May 2024, v2.00.0"], life.FindAll(".day").Select(day => day.TextContent));
        Assert.Equal(["Debuted", "Rerated", "Removed", "Revived"], life.FindAll(".piu-tag").Select(tag => tag.TextContent));
        Assert.Equal([true, false, false, false], life.FindAll("dd").Select(what => what.HasAttribute("data-undated")));
    }

    [Fact]
    public void AnEventHasItsLevelWithHowFarItMovedAndOneTakenOutHasNone()
    {
        var life = Draw(SampleCharts.IoliteSky, SampleLives.BackAgain);

        Assert.Equal(["Double 22", "Double 23, 1 harder", null, "Double 22, 1 easier"], life.FindAll("dd").Select(what => what.QuerySelector(".now") is { } now
            ? string.Join(", ", new[] { now.QuerySelector("img")!.GetAttribute("alt"), now.QuerySelector(".piu-delta")?.GetAttribute("aria-label") }.OfType<string>()) : null));
    }

    [Fact]
    public void OnAnOldMixACoOpHasItsPlayersBesideItsLevel()
    {
        var coop = SampleCharts.Odin with { Type = ChartType.CoOp, Level = 2 };
        var life = Draw(coop, [new LifeEvent(MixEnum.XX, LifeEventKind.Debuted) { Level = 19 }, new LifeEvent(MixEnum.Phoenix, LifeEventKind.Rerated) { Level = 2 }]);

        Assert.Equal(["Co-op, 2 players, level 19", "Co-op, 2 players"], life.FindAll(".now").Select(now => now.QuerySelector("[aria-label], img")!.GetAttribute("aria-label") ?? now.QuerySelector("img")!.GetAttribute("alt")));
    }

    private IRenderedComponent<ChartLife> Draw(Chart chart, IReadOnlyList<LifeEvent> events) => RenderComponent<ChartLife>(p => p.Add(l => l.Chart, chart).Add(l => l.Events, events));
}

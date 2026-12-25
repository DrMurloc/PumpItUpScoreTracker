using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class TitleLadderTests : ComponentTestBase
{
    private static readonly TitleStep[] Bracket = SampleTitles.Steps("BRACKET", "1:earned|2:earned|3|4|EXPERT:20");

    [Fact]
    public void EachStepSaysItsWholeTitleAndHowFarYouAre()
    {
        var ladder = Ladder(Bracket);

        Assert.Equal(["[BRACKET] LV.1, earned", "[BRACKET] LV.2, earned", "[BRACKET] LV.3, not yet", "[BRACKET] LV.4, not yet", "[BRACKET] EXPERT, 20% of the way"], ladder.FindAll(".step > .piu-hide").Select(words => words.TextContent));
        Assert.Equal(["1", "2", "3", "4", "EXPERT"], ladder.FindAll(".step > .n").Select(word => word.TextContent));
        Assert.Equal(["earned", "earned", "none", "none", "working"], ladder.FindAll(".step").Select(step => step.GetAttribute("data-state")));
        Assert.Equal(("BRACKET", "2 of 5"), (ladder.Find(".name").TextContent, ladder.Find(".words").TextContent));
    }

    [Theory]
    [InlineData(null, 4)]
    [InlineData("[BRACKET] LV.2", 1)]
    public void TheTabKeyStopsOnceWhereYouAre(string? picked, int entry)
    {
        var ladder = Ladder(Bracket, picked);

        Assert.Equal([entry], Enumerable.Range(0, 5).Where(at => ladder.FindAll(".step")[at].GetAttribute("tabindex") == "0"));
        Assert.Equal(picked == null ? [] : ["true"], ladder.FindAll("[aria-pressed=true]").Select(step => step.GetAttribute("aria-pressed")));
    }

    [Fact]
    public async Task APressHandsOverItsStep()
    {
        TitleStep? picked = null;
        var ladder = RenderComponent<TitleLadder>(p => p.Add(l => l.Name, "BRACKET").Add(l => l.Mix, MixEnum.Phoenix2).Add(l => l.Steps, Bracket).Add(l => l.Words, "2 of 5").Add(l => l.OnPick, EventCallback.Factory.Create<TitleStep>(this, step => picked = step)));

        await ladder.FindAll(".step")[2].ClickAsync(new MouseEventArgs());

        Assert.Equal(Bracket[2], picked);
    }

    [Fact]
    public void AStepThatAsksForOneChartShowsItAndAFamilyOfOneIsItsNameInTheColorOfHowRareItIs()
    {
        var boss = Ladder([new("[PRIME] SINGLE BOSS BREAKER", StepState.Earned) { Chart = SampleCharts.Paradoxx }, new("[PRIME] DOUBLE BOSS BREAKER", StepState.NotYet) { Chart = SampleCharts.Odin }]);
        var alone = Ladder([new("GOD OF CONTROL", StepState.Earned) { Rarity = RarityBand.Sapphire }]);

        Assert.Equal("[PRIME] SINGLE BOSS BREAKER, Paradoxx, Single 26, earned", boss.Find(".step > .piu-hide").TextContent);
        Assert.Equal((2, 2, 0), (boss.FindAll(".step > .piu-jacket[src]").Count, boss.FindAll(".step .piu-bubble[src]").Count, boss.FindAll(".step > .n").Count));
        Assert.Equal(("sapphire", true, 0), (alone.Find(".piu-ladder").GetAttribute("data-rare"), alone.Find(".piu-ladder").HasAttribute("data-one"), alone.FindAll(".step > .n").Count));
        Assert.Null(Ladder([new("GOD OF CONTROL", StepState.NotYet) { Rarity = RarityBand.Sapphire }]).Find(".piu-ladder").GetAttribute("data-rare"));
    }

    [Fact]
    public void OnlyAnImportCanTellIsALock()
    {
        var ladder = Ladder([new("VIP MEMBER", StepState.OfficialOnly) { Words = "VIP" }, new("VVIP MEMBER", StepState.OfficialOnly) { Words = "VVIP" }]);

        Assert.Equal("VIP MEMBER, only an official import can tell", ladder.Find(".step > .piu-hide").TextContent);
        Assert.Equal(2, ladder.FindAll(".mark svg").Count);
    }

    private IRenderedComponent<TitleLadder> Ladder(TitleStep[] steps, string? picked = null) =>
        RenderComponent<TitleLadder>(p => p.Add(l => l.Name, "BRACKET").Add(l => l.Mix, MixEnum.Phoenix2).Add(l => l.Steps, steps).Add(l => l.Words, steps.Length > 1 ? $"{steps.Count(step => step.State == StepState.Earned)} of {steps.Length}" : "").Add(l => l.PickedStep, picked));
}

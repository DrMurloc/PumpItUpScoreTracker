using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using ScoreTracker.Storybook.Frame;
using Xunit;

namespace ScoreTracker.Tests.Components.Storybook;

public sealed class PlaygroundTests : StorybookTestBase
{
    [Fact]
    [Trait("Verifies", "STORY-013")]
    public async Task ASettingThatIsTurnedIsDrawnAndWrittenAndOneNobodySetIsNot()
    {
        this.RenderInteractive();
        var play = Open("Button").FindComponent<LivePlay>();
        Assert.Equal("<Button Kind=\"Kind.Primary\" Icon=\"IconName.Add\" OnClick=\"Save\">Record a score</Button>", CodeOf(play));

        await Knob(play, "Kind").QuerySelectorAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = "on" });
        await Knob(play, "Disabled").QuerySelector("input")!.ChangeAsync(new ChangeEventArgs { Value = true });

        var button = play.Find(".play-stage .piu-btn");
        Assert.True(button.HasAttribute("disabled"));
        Assert.Equal("secondary", button.GetAttribute("data-kind"));
        Assert.Equal("<Button Icon=\"IconName.Add\" Disabled OnClick=\"Save\">Record a score</Button>", CodeOf(play));
    }

    [Fact]
    [Trait("Verifies", "STORY-013")]
    public async Task ASettingThatIsTurnedBackIsAsNobodySetsIt()
    {
        this.RenderInteractive();
        var play = Open("Button").FindComponent<LivePlay>();

        await Knob(play, "Icon").QuerySelector("select")!.ChangeAsync(new ChangeEventArgs { Value = "none" });
        await Knob(play, "Count").QuerySelector("input")!.InputAsync(new ChangeEventArgs { Value = "3" });
        Assert.Equal("Record a score3", play.Find(".play-stage .piu-btn").TextContent);
        Assert.Empty(play.FindAll(".play-stage svg"));

        await Knob(play, "Count").QuerySelector("input")!.InputAsync(new ChangeEventArgs { Value = "" });
        Assert.Equal("Record a score", play.Find(".play-stage .piu-btn").TextContent);
        Assert.Equal("<Button Kind=\"Kind.Primary\" OnClick=\"Save\">Record a score</Button>", CodeOf(play));
    }

    [Fact]
    [Trait("Verifies", "STORY-013")]
    public async Task WhatStandsInAPartIsAFileAndIsPrintedWhereItStands()
    {
        this.RenderInteractive();
        var play = Open("Panel").FindComponent<LivePlay>();

        await Knob(play, "Body").QuerySelectorAll("input")[2].ChangeAsync(new ChangeEventArgs { Value = "on" });
        await Knob(play, "Actions").QuerySelector("input")!.ChangeAsync(new ChangeEventArgs { Value = false });
        Assert.Equal("""
                     <Panel Title="October" Note="Best 12 charts count" Flush>
                         <ChildContent>
                             <Loading Skeleton="SkeletonShape.BoardRow" Count="4" />
                         </ChildContent>
                         <Foot>
                             <TextLink Href="#" Arrow="Arrow.On">See the full board</TextLink>
                         </Foot>
                     </Panel>
                     """.ReplaceLineEndings("\n"), CodeOf(play));

        await Knob(play, "Foot").QuerySelector("input")!.ChangeAsync(new ChangeEventArgs { Value = false });
        Assert.Empty(play.FindAll(".play-stage .foot"));
        Assert.Equal("""
                     <Panel Title="October" Note="Best 12 charts count" Flush>
                         <Loading Skeleton="SkeletonShape.BoardRow" Count="4" />
                     </Panel>
                     """.ReplaceLineEndings("\n"), CodeOf(play));
    }

    [Fact]
    [Trait("Verifies", "STORY-003")]
    public void UntilTheConnectionIsUpItIsWholeAndTakesNoPress()
    {
        var play = Open("IconButton").Find(".live");

        Assert.True(play.HasAttribute("inert"));
        Assert.Equal("Share", play.QuerySelector(".play-stage .piu-iconbtn")!.GetAttribute("aria-label"));
        Assert.Equal("<IconButton Icon=\"IconName.Share\" Label=\"Share\" OnClick=\"Share\" />", play.QuerySelector(".play-code code")!.TextContent);
    }

    [Fact]
    public void APageHasThePlaygroundItsStoryNames()
    {
        Problems.None(Stories.All.Select(story => Open(story.Name).FindComponents<Play>().Count == (story.Playground == null ? 0 : 1) ? null
            : $"{story.Title} {(story.Playground == null ? "has a <Play /> and no Playground in Stories" : "has a Playground in Stories and no <Play /> on its page")}"));
    }

    [Fact]
    public void EveryOptionOfEveryPlaygroundDrawsItsComponent()
    {
        foreach (var playground in Stories.All.Select(story => story.Playground).OfType<Playground>())
        foreach (var knob in playground.Knobs)
        foreach (var option in knob.Options.Append(knob.Start))
        {
            var turned = new Turned(playground.Knobs) { [knob.Name] = option };

            Assert.NotEmpty(Render(playground.Draw(turned)).Nodes);
            Assert.StartsWith($"<{Settings.NameOf(playground.Component)}", playground.Write(turned));
        }
    }

    [Fact]
    public void NoTwoKnobsTogetherBreakAComponent()
    {
        var problems = new List<string>();
        foreach (var story in Stories.All.Where(story => story.Playground != null))
        {
            var playground = story.Playground!;
            foreach (var (one, other) in playground.Knobs.SelectMany((knob, at) => playground.Knobs.Skip(at + 1).Select(next => (knob, next))))
            foreach (var (way, otherWay) in WaysOf(playground, one).SelectMany(_ => WaysOf(playground, other), (way, otherWay) => (way, otherWay)))
            {
                var refusal = Record.Exception(() => Render(playground.Draw(new Turned(playground.Knobs) { [one.Name] = way, [other.Name] = otherWay })));
                if (refusal != null) problems.Add($"{story.Title}, {one.Label} {way} and {other.Label} {otherWay}: {refusal.Message}");
            }

            DisposeComponents();
        }

        Problems.None(problems);
    }

    [Fact]
    public void EveryKnobTurnsSomething()
    {
        Problems.None(Stories.All.Where(story => story.Playground != null).SelectMany(story => story.Playground!.Knobs
            .Where(knob => !TurnsSomething(story.Playground, knob)).Select(knob => $"{knob.Label} turns nothing on {story.Title}")));
        Assert.False(TurnsSomething(new Playground(typeof(Button), new Knob("Knd", "primary", "quiet")), new Knob("Knd", "primary", "quiet")));
    }

    private bool TurnsSomething(Playground playground, Knob knob)
    {
        var start = new Turned(playground.Knobs);
        var others = playground.LookOf(knob) switch
        {
            KnobLook.Switch => [start.Is(knob.Name) ? "false" : "true"],
            KnobLook.Slider => [$"{knob.From}", $"{knob.To}"],
            KnobLook.Box => ["12"],
            _ => knob.Options
        };
        return others.Select(other => new Turned(playground.Knobs) { [knob.Name] = other })
            .Any(turned => playground.Write(turned) != playground.Write(start) || Render(playground.Draw(turned)).Markup != Render(playground.Draw(start)).Markup);
    }

    private static IEnumerable<string> WaysOf(Playground playground, Knob knob) => playground.LookOf(knob) switch
    {
        KnobLook.Switch => ["true", "false"],
        KnobLook.Slider => [$"{knob.From}", $"{knob.To}"],
        KnobLook.Box => ["12", knob.Start],
        _ => knob.Options
    };

    private static string CodeOf(IRenderedFragment play) => play.Find(".play-code code").TextContent;

    private static AngleSharp.Dom.IElement Knob(IRenderedFragment play, string label) =>
        play.FindAll(".knob").Single(knob => knob.QuerySelector("span")!.TextContent == label);
}

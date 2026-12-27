using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class SessionStripTests : ComponentTestBase
{
    private static readonly SessionBar[] Four = [new(30, 10, "Session 1"), new(1, 0, "Session 2"), new(0, 20, "Session 3"), new(0, 0, "Session 4")];

    private readonly List<int> _heard = [];

    public SessionStripTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-023")]
    public void EverySessionIsABarAsHighAsItsPassesWithItsBetterScoresOnTop()
    {
        var strip = Draw(1);

        Assert.Equal(["--v:1;--w:0.75", "--v:0.025;--w:1", "--v:0.5;--w:0", "--v:0;--w:0"], strip.FindAll(".bars > i").Select(bar => bar.GetAttribute("style")));
        Assert.Equal([false, true, false, false], strip.FindAll(".bars > i").Select(bar => bar.HasAttribute("data-now")));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-023")]
    public void ForAScreenReaderItIsOneSliderThatNamesTheSession()
    {
        var slider = Draw(2).Find("input");

        Assert.Equal(("range", "0", "3", "2"), (slider.GetAttribute("type"), slider.GetAttribute("min"), slider.GetAttribute("max"), slider.GetAttribute("value")));
        Assert.Equal(("Which session is shown", "Session 3"), (slider.GetAttribute("aria-label"), slider.GetAttribute("aria-valuetext")));
    }

    [Theory]
    [InlineData(0, 0, false, "--v:0;--w:0")]
    [InlineData(15, 5, true, "--v:0.5;--w:0.75")]
    [InlineData(100, 0, true, "--v:1;--w:1")]
    public void ThePlaceForTheNextSessionIsDashedUntilAnImportFillsIt(int fresh, int better, bool isFilling, string shape)
    {
        var next = Draw(3, new SessionBar(fresh, better, "")).Find(".bars > i:last-child");

        Assert.Equal((true, isFilling, shape), (next.HasAttribute("data-next"), next.HasAttribute("data-now"), next.GetAttribute("style")));
        Assert.Empty(Draw(3).FindAll("[data-next]"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-023")]
    public async Task ThePageHearsWhichSessionWasLetGo()
    {
        await Draw(3).Find(".piu-strip").TriggerEventAsync("onlightpicked", new LightPickedEventArgs { Number = 1, To = "1" });

        Assert.Equal([1], _heard);
    }

    [Fact]
    public void ItNeedsTheConnectionOnlyWhereThePageListensAndIsntThereWithoutASession()
    {
        Assert.False(Draw(0).Find(".piu-strip").HasAttribute("data-local"));
        Assert.True(RenderComponent<SessionStrip>(p => p.Add(s => s.Bars, Four)).Find(".piu-strip").HasAttribute("data-local"));
        Assert.Equal("", RenderComponent<SessionStrip>(p => p.Add(s => s.Bars, [])).Markup.Trim());
    }

    private IRenderedComponent<SessionStrip> Draw(int at, SessionBar? next = null) => RenderComponent<SessionStrip>(p => p.Add(s => s.Bars, Four).Add(s => s.Value, at).Add(s => s.Label, "Which session is shown").Add(s => s.Next, next)
        .Add(s => s.ValueChanged, EventCallback.Factory.Create<int>(this, _heard.Add)));
}

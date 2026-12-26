using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class DockTests : ComponentTestBase
{
    [Fact]
    public void ItSaysHowLongIsLeftAboveWhatCanBePressed()
    {
        var dock = RenderComponent<Dock>(p => p.Add(d => d.Note, "1:30:01 left, 8 charts").Add(d => d.Side, "<button>Discard</button>").Add(d => d.Main, "<button>Publish</button>"));

        Assert.Equal(("1:30:01 left, 8 charts", "1:30:01"), (dock.Find(".note").TextContent, dock.Find(".note > b").TextContent));
        Assert.Equal((".side: Discard", ".main: Publish"), ($".side: {dock.Find(".side").TextContent}", $".main: {dock.Find(".main").TextContent}"));
        Assert.Equal("What you can do here", dock.Find("[role=group]").GetAttribute("aria-label"));
    }

    [Fact]
    public async Task TheWayBackFromOneJobIsHeardAndNothingElseThatClosesInIt()
    {
        var heard = new List<bool>();
        var dock = RenderComponent<Dock>(p => p.Add(d => d.Focus, true).Add(d => d.FocusChanged, focus => heard.Add(focus)).AddUnmatched("id", "draw"));
        var bar = dock.Find("#draw");

        Assert.True(bar.HasAttribute("data-focus"));
        Assert.Equal("Exit full screen", bar.QuerySelector(".out")!.GetAttribute("aria-label"));
        await bar.TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Id = "a-menu", Open = false });
        Assert.Empty(heard);
        await bar.TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Id = "draw", Open = false });

        Assert.Equal([false], heard);
    }
}

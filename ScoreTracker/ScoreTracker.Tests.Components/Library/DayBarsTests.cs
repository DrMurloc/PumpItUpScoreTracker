using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class DayBarsTests : ComponentTestBase
{
    private static readonly DayBar[] Days = Enumerable.Range(0, 28).Select(at => new DayBar(at % 5, $"{at % 5} players")).ToArray();

    private readonly List<int?> _heard = [];

    public DayBarsTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "LIB-030")]
    public void FourWeeksAreABarADayAndOneSlider()
    {
        var strip = Draw();
        var slider = strip.Find("input");

        Assert.Equal(28, strip.FindAll(".bars > i").Count);
        Assert.Equal(["--h:0", "--h:0.25", "--h:0.5", "--h:0.75", "--h:1"], strip.FindAll(".bars > i").Take(5).Select(bar => bar.GetAttribute("style")));
        Assert.Equal("true", strip.Find(".bars").GetAttribute("aria-hidden"));
        Assert.Equal(("0", "27", "27", "A day in the last four weeks"), (slider.GetAttribute("min"), slider.GetAttribute("max"), slider.GetAttribute("value"), slider.GetAttribute("aria-label")));
    }

    [Theory]
    [Trait("Verifies", "LIB-030")]
    [InlineData(null, "Last 7 days", "Now, the last seven days", -1)]
    [InlineData(0, "26 Dec 2026 · 2 players", "26 Dec 2026, 2 players", 27)]
    [InlineData(14, "12 Dec 2026 · 3 players", "12 Dec 2026, 3 players", 13)]
    public void ItSaysWhichDayItStandsOnAndHasAWayBack(int? ago, string says, string aloud, int bar)
    {
        var strip = Draw(ago);

        Assert.Equal((says, aloud), (strip.Find("output").TextContent, strip.Find("input").GetAttribute("aria-valuetext")));
        Assert.Equal(bar < 0 ? [] : [bar], strip.FindAll(".bars > i").Select((each, at) => (each, at)).Where(each => each.each.HasAttribute("data-here")).Select(each => each.at));
        Assert.Equal((ago == null, "Back to now"), (strip.Find(".ends > button").HasAttribute("hidden"), strip.Find(".ends > button").TextContent));
    }

    [Theory]
    [InlineData("17", 17)]
    [InlineData("0", 0)]
    [InlineData(null, null)]
    public async Task ThePageHearsTheDayAndNothingForNow(string? to, int? ago)
    {
        await Draw(3).Find(".piu-daybars").TriggerEventAsync("onlightpicked", new LightPickedEventArgs { Number = 1, To = to });

        Assert.Equal([ago], _heard);
    }

    [Fact]
    [Trait("Verifies", "LIB-014")]
    public void ItNeedsTheConnectionOnlyWhereThePageListens()
    {
        Assert.False(Draw().Find(".piu-daybars").HasAttribute("data-local"));
        Assert.True(RenderComponent<DayBars>(p => p.Add(d => d.Days, Days).Add(d => d.Today, new DateOnly(2026, 12, 26))).Find(".piu-daybars").HasAttribute("data-local"));
    }

    private IRenderedComponent<DayBars> Draw(int? ago = null) => RenderComponent<DayBars>(p => p.Add(d => d.Days, Days).Add(d => d.Today, new DateOnly(2026, 12, 26)).Add(d => d.Value, ago)
        .Add(d => d.ValueChanged, EventCallback.Factory.Create<int?>(this, _heard.Add)));
}

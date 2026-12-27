using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class SmallBarsTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "WIRE-005")]
    public void EachDayIsABarOfTheMostWithWhatFailedOfItAndNoneOfItIsReadAloud()
    {
        var bars = Bars(new(8), new(1, 3), new(0), new(2) { Unknown = true });

        Assert.Equal("true", bars.Find(".piu-smallbars").GetAttribute("aria-hidden"));
        Assert.Equal(["--all:1;--failed:0", "--all:0.5;--failed:0.75", "--all:0;--failed:0", "--all:0.25;--failed:0"], bars.FindAll("i").Select(bar => bar.GetAttribute("style")));
        Assert.Equal([false, false, false, true], bars.FindAll("i").Select(bar => bar.HasAttribute("data-unknown")));
    }

    [Fact]
    [Trait("Verifies", "WIRE-005")]
    public void WhereNothingRanThereAreNoBarsAndTheWordsStandAlone()
    {
        Assert.Empty(Bars(new(0), new(0) { Unknown = true }).Markup.Trim());
        Assert.Empty(Bars().Markup.Trim());
    }

    private IRenderedComponent<SmallBars> Bars(params SmallBar[] days) => RenderComponent<SmallBars>(p => p.Add(b => b.Items, days));
}

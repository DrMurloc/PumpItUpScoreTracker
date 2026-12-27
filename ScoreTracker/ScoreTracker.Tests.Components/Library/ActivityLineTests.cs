using Bunit;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ActivityLineTests : ComponentTestBase
{
    public ActivityLineTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    public void ABarForEachChartSaysHowManyPlayersItHas()
    {
        var line = Line(SampleWeek.Keys);

        Assert.Equal(SampleWeek.Keys.Select(key => $"--n:{key.Players}"), line.FindAll("i").Select(bar => bar.GetAttribute("style")));
        Assert.Equal(["s21"], line.FindAll("[data-chosen]").Select(bar => bar.GetAttribute("data-key")));
        Assert.Equal("true", line.Find(".piu-activity").GetAttribute("aria-hidden"));
    }

    [Fact]
    public void AFullBarIsTheBusiestChartAndNeverLessThanSix()
    {
        Assert.Equal("--most:17", Line(SampleWeek.Keys).Find(".piu-activity").GetAttribute("style"));
        Assert.Equal("--most:6", Line(SampleWeek.KeysOfRivals).Find(".piu-activity").GetAttribute("style"));
    }

    private IRenderedComponent<ActivityLine> Line(IReadOnlyList<DeckKey> keys) => RenderComponent<ActivityLine>(p => p.Add(l => l.Deck, "week").Add(l => l.Keys, keys).Add(l => l.Open, SampleWeek.Open));
}

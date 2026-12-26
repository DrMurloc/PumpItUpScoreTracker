using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class RangeSliderTests : ComponentTestBase
{
    private readonly List<NumberSpan> _heard = [];

    public RangeSliderTests()
    {
        this.RenderInteractive();
    }

    [Theory]
    [InlineData(90, 135, null, "1:30 to 2:15")]
    [InlineData(120, 120, null, "2:00 only")]
    [InlineData(60, 380, null, "1:00 to 6:20")]
    [InlineData(60, 380, "Any", "Any")]
    [InlineData(90, 380, "Any", "1:30 and up")]
    [InlineData(60, 150, "Any", "Up to 2:30")]
    [InlineData(null, 135, null, "2:15")]
    public void TheWordsBesideItAlwaysSayTheAnswer(int? from, int to, string? none, string says)
    {
        var line = Draw(new NumberSpan(from, to), p => p.Add(r => r.NoneWords, none).Add(r => r.Format, seconds => TimeSpan.FromSeconds(seconds).ToString(@"m\:ss")));

        Assert.Equal(says, line.Find("output").TextContent);
        Assert.Equal(from == null ? 1 : 2, line.FindAll("input[type=range]").Count);
    }

    [Theory]
    [InlineData(0, "120", 120, 135)]
    [InlineData(0, "300", 135, 135)]
    [InlineData(1, "200", 90, 200)]
    [InlineData(1, "60", 90, 90)]
    public async Task AHandleSendsBothEndsAndNeverPassesTheOther(int handle, string to, int low, int high)
    {
        var line = Draw(new NumberSpan(90, 135));

        await line.FindAll("input")[handle].ChangeAsync(new ChangeEventArgs { Value = to });

        Assert.Equal([new NumberSpan(low, high)], _heard);
    }

    [Fact]
    [Trait("Verifies", "LIB-002")]
    public void EachHandleHasANameAndSaysItsValueInTheReadersWords()
    {
        var line = Draw(new NumberSpan(90, 135), p => p.Add(r => r.Format, seconds => $"{seconds} s"));

        Assert.Equal([("Song length, from", "90 s"), ("Song length, to", "135 s")], line.FindAll("input").Select(input => (input.GetAttribute("aria-label"), input.GetAttribute("aria-valuetext"))));
        Assert.Equal("Song length", line.Find($"#{line.Find("[role=group]").GetAttribute("aria-labelledby")}").TextContent);
        var one = Draw(new NumberSpan(To: 90));
        Assert.Equal((one.Find("input").Id, "90"), (one.Find("label").GetAttribute("for"), one.Find("input").GetAttribute("aria-valuetext")));
    }

    [Fact]
    public void EveryLevelsBubbleIsInItsHandleAndOnlyItsOwnShows()
    {
        var line = RenderComponent<RangeSlider>(p => p.Add(r => r.Label, "Singles").Add(r => r.Min, 19).Add(r => r.Max, 26).Add(r => r.Value, new NumberSpan(20, 23)).Add(r => r.Bubbles, new FolderKind(MixEnum.Phoenix2, ChartType.Single)).Add(r => r.Counts, [1, 12, 24, 9, 3, 2, 3, 1]).Add(r => r.Ticks, [19, 26]));

        Assert.Equal("S20 to S23", line.Find("output").TextContent);
        Assert.Equal(["20", "23"], line.FindAll(".hand > :not([hidden])").Select(bubble => bubble.GetAttribute("data-of")));
        Assert.Equal(16, line.FindAll(".hand > span").Count);
        Assert.Equal([false, true, true, true, true, false, false, false], line.FindAll(".hist > i").Select(bar => bar.HasAttribute("data-in")));
        Assert.Equal(["19", "26"], line.FindAll(".ticks > span").Select(tick => tick.TextContent));
    }

    private IRenderedComponent<RangeSlider> Draw(NumberSpan value, Action<ComponentParameterCollectionBuilder<RangeSlider>>? more = null) => RenderComponent<RangeSlider>(p =>
    {
        p.Add(r => r.Label, "Song length").Add(r => r.Min, 60).Add(r => r.Max, 380).Add(r => r.Step, 5).Add(r => r.Value, value).Add(r => r.ValueChanged, EventCallback.Factory.Create<NumberSpan>(this, _heard.Add));
        more?.Invoke(p);
    });
}

using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Web.Components;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RangeSliderTests : ComponentTestBase
{
    private IRenderedComponent<RangeSlider> Render(int min = 10, int max = 26, int valueMin = 16,
        int valueMax = 18, bool disabled = false, Action<int>? onMin = null, Action<int>? onMax = null,
        Func<int, string>? format = null)
    {
        return RenderComponent<RangeSlider>(p => p
            .Add(x => x.Label, "Singles")
            .Add(x => x.Prefix, "S")
            .Add(x => x.Min, min)
            .Add(x => x.Max, max)
            .Add(x => x.ValueMin, valueMin)
            .Add(x => x.ValueMax, valueMax)
            .Add(x => x.Disabled, disabled)
            .Add(x => x.Format, format)
            .Add(x => x.ValueMinChanged, onMin ?? (_ => { }))
            .Add(x => x.ValueMaxChanged, onMax ?? (_ => { })));
    }

    private static IElement Thumb(IRenderedComponent<RangeSlider> cut, int index)
    {
        return cut.FindAll("input[type=range]")[index];
    }

    [Fact]
    public void PrintsTheWorkingRangeBesideTheLabel()
    {
        var cut = Render();

        Assert.Equal("S16 – S18", cut.Find(".range-slider-value").TextContent);
    }

    [Fact]
    public void DisabledReadsOff()
    {
        var cut = Render(disabled: true);

        Assert.Equal("Off", cut.Find(".range-slider-value").TextContent);
    }

    [Fact]
    public async Task ReleasingTheMinThumbRaisesValueMinChanged()
    {
        int? changed = null;
        var cut = Render(onMin: v => changed = v);

        await Thumb(cut, 0).ChangeAsync(new ChangeEventArgs { Value = "14" });

        Assert.Equal(14, changed);
    }

    [Fact]
    public void TheDragNeverReachesTheServer()
    {
        var cut = Render();

        Assert.All(cut.FindAll("input[type=range]"),
            input => Assert.False(input.HasAttribute("blazor:oninput")));
        Assert.True(cut.Find(".range-slider").HasAttribute("data-range-slider"));
        Assert.True(cut.Find(".range-slider-value").HasAttribute("data-range-readout"));
        Assert.True(cut.Find(".range-slider-fill").HasAttribute("data-range-fill"));
    }

    [Fact]
    public void TheThumbsSitWhereTheCommittedRangeIs()
    {
        var cut = Render();

        Assert.Equal("16", Thumb(cut, 0).GetAttribute("value"));
        Assert.Equal("18", Thumb(cut, 1).GetAttribute("value"));
    }

    [Fact]
    public async Task MinThumbDraggedPastMaxSwapsTheEnds()
    {
        int? minChanged = null;
        int? maxChanged = null;
        var cut = Render(onMin: v => minChanged = v, onMax: v => maxChanged = v);

        await Thumb(cut, 0).ChangeAsync(new ChangeEventArgs { Value = "22" });

        Assert.Equal(18, minChanged);
        Assert.Equal(22, maxChanged);
    }

    [Fact]
    public async Task MaxThumbDraggedBelowMinSwapsTheEnds()
    {
        int? minChanged = null;
        int? maxChanged = null;
        var cut = Render(onMin: v => minChanged = v, onMax: v => maxChanged = v);

        await Thumb(cut, 1).ChangeAsync(new ChangeEventArgs { Value = "12" });

        Assert.Equal(12, minChanged);
        Assert.Equal(16, maxChanged);
    }

    [Fact]
    public async Task CoincidentThumbsAtTheTopCanStillBeSeparated()
    {
        int? minChanged = null;
        var cut = Render(valueMin: 26, valueMax: 26, onMin: v => minChanged = v);

        await Thumb(cut, 1).ChangeAsync(new ChangeEventArgs { Value = "20" });

        Assert.Equal(20, minChanged);
    }

    [Fact]
    public async Task AReleaseOutsideTheScaleLandsOnTheScale()
    {
        int? changed = null;
        var cut = Render(onMin: v => changed = v);

        await Thumb(cut, 0).ChangeAsync(new ChangeEventArgs { Value = "3" });

        Assert.Equal(10, changed);
    }

    [Fact]
    public void TheFillMeasuresAgainstTheThumbInsetRatherThanTheBox()
    {
        var style = Render().Find(".range-slider-fill").GetAttribute("style") ?? string.Empty;

        Assert.Contains("0.375 * (100% - var(--range-thumb))", style);
        Assert.Contains("0.5 * (100% - var(--range-thumb))", style);
    }

    [Fact]
    public void AScaleThatFormatsHandsDownItsWordingForEveryStop()
    {
        var cut = Render(min: 0, max: 3, format: v => $"{v}:00");

        Assert.Equal("[\"0:00\",\"1:00\",\"2:00\",\"3:00\"]",
            cut.Find(".range-slider").GetAttribute("data-range-labels"));
    }

    [Fact]
    public void APlainScaleShipsItsPrefixInsteadOfATable()
    {
        var cut = Render();

        Assert.False(cut.Find(".range-slider").HasAttribute("data-range-labels"));
        Assert.Equal("S", cut.Find(".range-slider").GetAttribute("data-range-prefix"));
    }
}

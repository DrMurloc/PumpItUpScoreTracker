using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class QuickFilterTests : ComponentTestBase
{
    private readonly List<bool> _heard = [];

    public QuickFilterTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-010")]
    public void ItSaysHowManyAPressLeavesAndWhatItAsksOverThreeJackets()
    {
        var filter = Draw(7080, on: false);

        Assert.Equal("7,080 Not passed", string.Join(' ', filter.Find("label").TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));
        Assert.Equal(SampleSongs.All.Take(3).Select(song => song.ImagePath.ToString()), filter.FindAll(".pics img").Select(picture => picture.GetAttribute("src")));
        Assert.Equal("true", filter.Find(".pics").GetAttribute("aria-hidden"));
    }

    [Theory]
    [Trait("Verifies", "MIXKIT-010")]
    [InlineData(5, false, false)]
    [InlineData(0, false, true)]
    [InlineData(0, true, false)]
    public async Task OneThatWouldLeaveNothingAnswersNoPressUnlessItIsOn(int charts, bool on, bool isOff)
    {
        var filter = Draw(charts, on);
        Assert.Equal(isOff, filter.Find("input").HasAttribute("disabled"));
        if (isOff) return;

        await filter.Find("input").ChangeAsync(new ChangeEventArgs { Value = !on });

        Assert.Equal([!on], _heard);
    }

    [Theory]
    [InlineData("Not passed", 10)]
    [InlineData("Downrated from Phoenix", 12)]
    [InlineData("New in v1.03.0", 7)]
    [InlineData("未クリア", 10)]
    [InlineData("Phoenixか\u2060ら\u2060昇\u2060格", 10)]
    public void ItAsksForTheRoomOfItsLongerLineOfTwo(string label, int letters)
    {
        Assert.Equal($"--longest:{letters}", RenderComponent<QuickFilter>(p => p.Add(f => f.Label, label).Add(f => f.Charts, 1)).Find("label").GetAttribute("style"));
    }

    private IRenderedComponent<QuickFilter> Draw(int charts, bool on) =>
        RenderComponent<QuickFilter>(p => p.Add(f => f.Label, "Not passed").Add(f => f.Charts, charts).Add(f => f.Songs, SampleSongs.All).Add(f => f.On, on).Add(f => f.OnChanged, isOn => _heard.Add(isOn)));
}

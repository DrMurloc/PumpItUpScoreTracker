using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ProgressBarTests : ComponentTestBase
{
    [Theory]
    [InlineData(41, 214, "41 of 214", "41", "19")]
    [InlineData(137.55, 200, "137.55 of 200", "137.55", "68")]
    [InlineData(996, 1000, "996 of 1,000", "996", "99")]
    [InlineData(60.0000000001, 100, "60 of 100", "60", "60")]
    [InlineData(214, 214, "214 of 214", "214", "100")]
    [InlineData(230, 214, "230 of 214", "230", "100")]
    [InlineData(5, 0, "5 of 0", "5", "0")]
    public void ItSaysHowMuchOfHowMuchInWordsAndToAScreenReader(double value, double max, string words, string bold, string percent)
    {
        var bar = Draw(p => p.Add(b => b.Value, value).Add(b => b.Max, max));
        var meter = bar.Find("[role=progressbar]");

        Assert.Equal((words, bold), (bar.Find(".words").TextContent, bar.Find(".words b").TextContent));
        Assert.Equal(("Scores read", percent, words), (meter.GetAttribute("aria-label"), meter.GetAttribute("aria-valuenow"), meter.GetAttribute("aria-valuetext")));
    }

    [Theory]
    [InlineData("2:52 left", "2:52")]
    [InlineData("150,95 de 1.500", "150,95")]
    [InlineData("71 days left", "71")]
    [InlineData("Nearly there", null)]
    public void WordsOfItsOwnHaveTheirFirstNumberInBold(string words, string? bold)
    {
        var bar = Draw(p => p.Add(b => b.Value, 1).Add(b => b.Max, 2).Add(b => b.Words, words));

        Assert.Equal((words, bold), (bar.Find(".words").TextContent, bar.FindAll(".words b").SingleOrDefault()?.TextContent));
    }

    [Fact]
    public void WhatIsNewIsAPartOfItsOwn()
    {
        var bar = Draw(p => p.Add(b => b.Value, 150).Add(b => b.Max, 200).Add(b => b.Gained, 20));

        Assert.Equal(["was", "gain"], bar.FindAll(".piu-meter[data-gained] > i").Select(part => part.ClassName));
        Assert.All(bar.FindAll(".piu-meter > i"), part => Assert.Equal("--from:0.65;--v:0.75", part.GetAttribute("style")));
        Assert.Equal("--v:0.75", Draw(p => p.Add(b => b.Value, 150).Add(b => b.Max, 200)).Find(".piu-meter > i").GetAttribute("style"));
    }

    [Theory]
    [InlineData(Tone.Good, 214, "ok", 1)]
    [InlineData(Tone.Good, 100, "ok", 0)]
    [InlineData(Tone.Caution, 100, "warn", 1)]
    [InlineData(Tone.Plain, 214, null, 0)]
    [InlineData(Tone.Danger, 100, null, 0)]
    public void ASignStandsBesideWhatIsDoneOrNearlyGone(Tone tone, double value, string? color, int signs)
    {
        var bar = Draw(p => p.Add(b => b.Value, value).Add(b => b.Max, 214).Add(b => b.Tone, tone));

        Assert.Equal((color, signs), (bar.Find(".piu-progress").GetAttribute("data-tone"), bar.FindAll(".words > svg").Count));
    }

    [Fact]
    public void LevelsOnTheWayStandWhereTheyAreAndTheOnesYouPassedAreLit()
    {
        var bar = Draw(p => p.Add(b => b.Value, 737.55).Add(b => b.Max, 1000).Add(b => b.Marks, [new BarMark("LV.2", 200), new BarMark("LV.3", 400), new BarMark("LV.5", 800)]));

        Assert.Equal(["--at:0.2", "--at:0.4", "--at:0.8"], bar.FindAll(".marks > span").Select(mark => mark.GetAttribute("style")));
        Assert.Equal([true, true, false], bar.FindAll(".marks > span").Select(mark => mark.HasAttribute("data-passed")));
    }

    [Fact]
    public void AWordThatWouldTouchTheOneBeforeItIsHiddenAtThatWidthAndItsMarkStays()
    {
        var bar = Draw(p => p.Add(b => b.Value, 1).Add(b => b.Max, 1500).Add(b => b.Marks, Enumerable.Range(2, 9).Select(level => new BarMark($"LV.{level}", level <= 6 ? (level - 1) * 200 : (level - 6) * 100 + 1000)).ToArray()));
        var hides = bar.FindAll(".marks > span").Select(mark => mark.GetAttribute("data-hide")).ToArray();

        Assert.Equal(9, hides.Length);
        Assert.Null(hides[0]);
        Assert.Contains("9", hides[1]!.Split(' '));
        Assert.DoesNotContain("60", hides.SelectMany(hide => hide?.Split(' ') ?? []));
    }

    private IRenderedComponent<ProgressBar> Draw(Action<ComponentParameterCollectionBuilder<ProgressBar>> more) => RenderComponent<ProgressBar>(p =>
    {
        p.Add(b => b.Label, "Scores read");
        more(p);
    });
}

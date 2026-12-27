using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ClosestTests
{
    private static readonly Chart[] Charts =
    [
        SampleCharts.EightSix, SampleCharts.NineteenFifty, SampleCharts.Odin, SampleCharts.Altale, SampleCharts.AltaleSingle, SampleCharts.Cleaner,
        SampleCharts.Paradoxx, SampleCharts.Digitalis, SampleCharts.EightSixFullSong,
        SampleCharts.Odin with { Type = ChartType.CoOp, Level = 2 }, SampleCharts.Odin with { Type = ChartType.CoOp, Level = 3 },
        SampleCharts.Odin with { Level = 6, Slot = LegacySlot.Hard, Mix = MixEnum.Exceed }, SampleCharts.Odin with { Level = 6, Slot = LegacySlot.Crazy, Mix = MixEnum.Exceed }
    ];

    [Fact]
    [Trait("Verifies", "LIB-020")]
    public void WhatStartsWithTheLettersComesFirstThenAWordInsideThatDoesThenWhatHoldsThem()
    {
        Assert.Equal(["Odin", "Odin’s Eye", "Good Odin", "Prodin"], Names("odin", "Prodin", "Good Odin", "Odin’s Eye", "Altale", "Odin"));
        Assert.Equal(["Cut Paradoxx", "PARADOXX - SHORT CUT -"], Names("cut para", "PARADOXX - SHORT CUT -", "Cut Paradoxx", "Paradoxx"));
        Assert.Equal(["Rocío", "ZEROMISS"], Names("ro", "ZEROMISS", "Rocío"));
    }

    [Theory]
    [InlineData("86", "8 6")]
    [InlineData("8 6", "8 6")]
    [InlineData("1950", "1950")]
    [InlineData("solene", "Solène")]
    [InlineData("SOLÈNE", "Solène")]
    [InlineData("friend", "F(R)IEND")]
    [InlineData("디", "디스트릭트 1")]
    [InlineData("디ㅅ", "디스트릭트 1")]
    [InlineData("디슽", "디스트릭트 1")]
    [InlineData("디스트", "디스트릭트 1")]
    [InlineData("릭", "디스트릭트 1")]
    public void SpacesSignsAccentsAndHalfAKoreanLetterDoNotCount(string typed, string name)
    {
        Assert.Equal([name], Names(typed, "Altale", name));
    }

    [Theory]
    [InlineData("odin", "good night")]
    [InlineData("dn", "good night")]
    [InlineData("-", "PARADOXX - SHORT CUT -")]
    [InlineData("", "Odin")]
    [InlineData("   ", "Odin")]
    public void LettersThatAreNotThereAndSignsAloneFindNothing(string typed, string name)
    {
        Assert.Empty(Names(typed, name));
    }

    [Theory]
    [InlineData("odin d", "D23 Hard 6 Crazy 6")]
    [InlineData("odin d2", "D23")]
    [InlineData("odin d23", "D23")]
    [InlineData("odin d 23", "D23")]
    [InlineData("odin s", "")]
    [InlineData("d23", "D23 Altale D23")]
    [InlineData("s2", "8 6 S20 1950 S25 Altale S21 Cleaner - SHORT CUT - S22 Paradoxx S26 8 6 - FULL SONG - S21")]
    [InlineData("odin c2", "CoOp2")]
    [InlineData("odin co-op 3", "CoOp3")]
    [InlineData("hard 6", "Hard 6")]
    [InlineData("odin crazy", "Crazy 6")]
    public void ALevelAfterTheNameKeepsToIt(string typed, string finds)
    {
        var found = Closest.Among(Charts.Select(chart => new Found<Chart>(chart, FoundKind.Chart, chart.Song.Name) { Mix = chart.Mix }), typed);

        Assert.Equal(finds, string.Join(' ', found.Select(each => each.Name == "Odin" ? each.Item.DifficultyDisplay : $"{each.Name} {each.Item.DifficultyDisplay}")));
    }

    [Fact]
    public void AGameTagFindsItsPlayerAsWellAsTheName()
    {
        Found<string>[] players = [new("a", FoundKind.Player, "Jonas") { Also = "KELLERKIND" }, new("b", FoundKind.Player, "Luzia")];

        Assert.Equal("Jonas", Assert.Single(Closest.Among(players, "keller")).Name);
        Assert.Equal("Jonas", Assert.Single(Closest.Among(players, "jon")).Name);
    }

    [Fact]
    public void AmongEquallyCloseOnesTheSameNameIsFirstAndTheRestStandAsTheyWere()
    {
        Assert.Equal(["Good Night", "Good Night - FULL SONG -", "Good Nights"], Names("good night", "Good Night - FULL SONG -", "Good Night", "Good Nights"));
    }

    [Fact]
    [Trait("Verifies", "LIB-020")]
    public void ALongTextFindsWhatItsFirstHundredLettersFind()
    {
        var name = string.Concat(Enumerable.Repeat("Paradoxx ", 14)).Trim();

        Assert.Equal([name], Names($"  {name[..100]} and more than that", name, "Altale"));
        Assert.Empty(Names($"{name[..90]} and more than that", name, "Altale"));
    }

    private static IEnumerable<string> Names(string typed, params string[] names) =>
        Closest.Among(names.Select(name => new Found<string>(name, FoundKind.Plain, name)), typed).Select(each => each.Name);
}

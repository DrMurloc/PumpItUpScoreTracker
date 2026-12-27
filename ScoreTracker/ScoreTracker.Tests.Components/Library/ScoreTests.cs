using System.Reflection;
using Bunit;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ScoreTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "GAMELIB-001")]
    public void ABrokenRunSaysItsGradeItsNumberAndBrokenAndHasNoPlate()
    {
        var score = Draw(new ScoreEntry(897_482, ScoreResult.Broken), MixEnum.Phoenix2);

        Assert.Equal(("A", "897,482", "Broken"), (score.Find("img.piu-grade").GetAttribute("alt"), score.Find(".n").TextContent, score.Find(".broken").TextContent));
        Assert.EndsWith("letters/a_broken.png", score.Find("img.piu-grade").GetAttribute("src"));
        Assert.NotNull(score.Find(".piu-score").GetAttribute("data-broken"));
        Assert.Empty(score.FindAll(".piu-plate"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-001")]
    public void AResultIsAPlateOrBrokenSoNothingCanBeBoth()
    {
        Assert.Null(ScoreResult.Broken.Plate);
        Assert.All(Enum.GetValues<PhoenixPlate>(), plate => Assert.False(((ScoreResult)(PhoenixPlate?)plate).IsBroken));
        Assert.Empty(typeof(ScoreResult).GetConstructors());
        Assert.All(typeof(ScoreEntry).GetConstructors().Select(way => way.GetParameters().Select(p => p.ParameterType).ToArray()),
            takes => Assert.False(takes.Any(type => type == typeof(PhoenixPlate) || type == typeof(PhoenixPlate?)), string.Join(", ", takes.Select(type => type.Name))));
        Assert.DoesNotContain(typeof(ScoreEntry).GetProperties().Concat(typeof(ScoreResult).GetProperties()), part => part.CanWrite);
        Assert.DoesNotContain(typeof(ScoreEntry).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => (ScoreEntry)field.GetValue(null)!), entry => entry.Result is { IsBroken: true, Plate: not null });
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-001")]
    [InlineData(MixEnum.Phoenix2, "AA", "letters/aa.png", "Talented Game", "plates/tg.png")]
    [InlineData(MixEnum.Phoenix, "AA+", "letters/aaplus.png", "Talented Game", "plates/tg.png")]
    [InlineData(MixEnum.RiseArcade, "AA", "letters/aa.png", "Talented Game", "plates/tg.png")]
    public void TheMixDecidesTheGradeOfANumberAndDrawsBoth(MixEnum mix, string grade, string letter, string plate, string picture)
    {
        var score = Draw(new ScoreEntry(928_410, PhoenixPlate.TalentedGame), mix);
        var (above, under) = (score.Find(".art > img.piu-grade"), score.Find(".art > img.piu-plate"));

        Assert.Equal((grade, plate, "928,410"), (above.GetAttribute("alt"), under.GetAttribute("alt"), score.Find(".n").TextContent));
        Assert.EndsWith(letter, above.GetAttribute("src"));
        Assert.EndsWith(picture, under.GetAttribute("src"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-001")]
    public void WhatAMixDoesNotHaveIsLeftOut()
    {
        var rise = Draw(new ScoreEntry(991_000, PhoenixPlate.UltimateGame), MixEnum.Rise);

        Assert.Equal(("SSS", "Full Combo"), (rise.Find("img.piu-grade").GetAttribute("alt"), rise.Find("img.piu-plate").GetAttribute("alt")));
        Assert.EndsWith("letters/Rise/sss.png", rise.Find("img.piu-grade").GetAttribute("src"));
        Assert.Empty(Draw(new ScoreEntry(928_410, PhoenixPlate.TalentedGame), MixEnum.Rise).FindAll(".piu-plate"));
        Assert.Empty(Draw(new ScoreEntry(PhoenixLetterGrade.SS, PhoenixPlate.PerfectGame), MixEnum.XX).FindAll(".piu-plate"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-001")]
    public void WhatIsNotKnownIsLeftOutAndTheLeastThereIsIsAWord()
    {
        Assert.Equal(("grade", "SS+", 0), Shape(new ScoreEntry(PhoenixLetterGrade.SSPlus, PhoenixPlate.MarvelousGame), MixEnum.Phoenix2));
        Assert.Equal(("grade", "SS", 0), Shape(new ScoreEntry(XXLetterGrade.SS), MixEnum.XX));
        Assert.Equal(("stack", "SS", 1), Shape(new ScoreEntry(XXLetterGrade.SS, 92_310_500), MixEnum.XX));
        Assert.Equal(["Passed", "Broken"], new[] { ScoreEntry.Passed, ScoreEntry.Broken }.Select(entry => Draw(entry, MixEnum.Phoenix2).Find(".n[data-word]").TextContent));

        (string?, string?, int) Shape(ScoreEntry entry, MixEnum mix)
        {
            var score = Draw(entry, mix);
            return (score.Find(".piu-score").GetAttribute("data-shape"), score.Find("img.piu-grade").GetAttribute("alt"), score.FindAll(".n").Count);
        }
    }

    [Fact]
    public void AMillionIsAPerfectGameWhateverPlateWasTyped()
    {
        foreach (var entry in new[] { new ScoreEntry(1_000_000), new ScoreEntry(1_000_000, PhoenixPlate.FairGame) })
        {
            var score = Draw(entry, MixEnum.Phoenix2);
            Assert.Equal("Perfect Game", score.Find("img.piu-plate").GetAttribute("alt"));
            Assert.True(score.Find(".piu-score").HasAttribute("data-full"));
        }
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-001")]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    public void NoNumberGivesABrokenScoreAPlateNotEvenAMillion(MixEnum mix)
    {
        foreach (var number in Enumerable.Range(0, 101).Select(step => step * 10_000))
        {
            var score = Draw(new ScoreEntry(number, ScoreResult.Broken), mix);
            Assert.Equal("Broken", score.Find(".broken").TextContent);
            Assert.Empty(score.FindAll(".piu-plate"));
        }
    }

    [Theory]
    [InlineData(ScoreParts.GradeOnly, "grade", 1, 0, 0)]
    [InlineData(ScoreParts.NumberOnly, "number", 0, 0, 1)]
    [InlineData(ScoreParts.Full, "stack", 1, 1, 1)]
    public void OnePartCanStandAlone(ScoreParts show, string shape, int grades, int plates, int numbers)
    {
        var score = Draw(new ScoreEntry(986_593, PhoenixPlate.MarvelousGame), MixEnum.Phoenix2, show);

        Assert.Equal((shape, grades, plates, numbers), (score.Find(".piu-score").GetAttribute("data-shape"), score.FindAll("img.piu-grade").Count, score.FindAll("img.piu-plate").Count, score.FindAll(".n").Count));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-001")]
    public void ABrokenGradeAloneStillSaysItToWhoCannotSeeIt()
    {
        var score = Draw(new ScoreEntry(897_482, ScoreResult.Broken), MixEnum.Phoenix2, ScoreParts.GradeOnly);

        Assert.Equal("Broken", score.Find(".piu-hide").TextContent);
        Assert.Empty(score.FindAll(".piu-plate, .n"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-002")]
    public void RightBehindEachPictureAreItsLetters()
    {
        var score = Draw(new ScoreEntry(986_593, PhoenixPlate.MarvelousGame), MixEnum.Phoenix2);

        Assert.Equal(("SS+", "SS+"), (score.Find("img.piu-grade + [data-instead]").TextContent, score.Find("img.piu-grade + [data-instead]").GetAttribute("aria-label")));
        Assert.Equal(("MG", "Marvelous Game"), (score.Find("img.piu-plate + [data-instead]").TextContent, score.Find("img.piu-plate + [data-instead]").GetAttribute("aria-label")));
    }

    public static TheoryData<StageEnd, string> Ends => new()
    {
        { new StageEnd(47), "Stage break\u00a0· 47% in" },
        { new StageEnd(null), "Stage break" },
        { new StageEnd(12, StageBreakCause.WalkedOff), "Walk off\u00a0· 12% in" },
        { new StageEnd(null, StageBreakCause.WalkedOff), "Walk off" },
        { new StageEnd(30, new StageBreakCause(true, null, null)) { MaybeTheOtherPad = true }, "Stage break\u00a0· likely a Pass command on the other pad" },
        { new StageEnd(30, new StageBreakCause(true, null, null)), "Stage break\u00a0· couldn't determine what caused stage break" }
    };

    [Theory]
    [MemberData(nameof(Ends))]
    public void APlayThatEndedEarlySaysHowFarInItWasAndWhatEndedIt(StageEnd end, string words)
    {
        var score = Draw(new ScoreEntry(end), MixEnum.Phoenix2);

        Assert.Equal(words, score.Find(".n[data-ended]").TextContent);
        Assert.NotNull(score.Find(".piu-score").GetAttribute("data-broken"));
    }

    [Fact]
    public void APassCommandThatEndedItIsItsPictureAndIsSaidOnce()
    {
        var byGrade = Draw(new ScoreEntry(new StageEnd(63, new StageBreakCause(true, null, PhoenixLetterGrade.SSS))), MixEnum.Phoenix2);
        var byPlate = Draw(new ScoreEntry(new StageEnd(null, new StageBreakCause(true, PhoenixPlate.MarvelousGame, null))), MixEnum.Phoenix2);

        Assert.EndsWith("commands/Pass_Grade_SSS.png", byGrade.Find("img.piu-art").GetAttribute("src"));
        Assert.Equal(("", "Pass SSS ended this stage"), (byGrade.Find("img").GetAttribute("alt"), byGrade.Find(".piu-hide").TextContent));
        Assert.EndsWith(" 63% in", byGrade.Find(".n").TextContent);
        Assert.EndsWith("commands/Pass_Plate_MG.png", byPlate.Find("img.piu-art").GetAttribute("src"));
        Assert.Equal("Pass MG", byPlate.Find("[data-instead]").TextContent);
    }

    private IRenderedComponent<Score> Draw(ScoreEntry entry, MixEnum mix, ScoreParts show = ScoreParts.Full) =>
        RenderComponent<Score>(p => p.Add(s => s.Value, entry).Add(s => s.Mix, mix).Add(s => s.Show, show));
}

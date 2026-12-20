using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class SuggestedTitleLevelTests
{
    private static Title Titled(string name)
    {
        return Phoenix2TitleList.BuildList().Single(t => t.Name == (Name)name);
    }

    private static SuggestedLevel Suggestion(string title)
    {
        var suggestion = SuggestedTitleLevel.For(Titled(title));
        Assert.NotNull(suggestion);
        return suggestion!;
    }

    private static SuggestedRung RungAt(string title, PhoenixLetterGrade grade)
    {
        var rungs = Suggestion(title).Rungs;
        var rung = rungs.FirstOrDefault(r => r.Grade <= grade);
        Assert.NotNull(rung);
        return rung!;
    }

    private static string Folder(string title, PhoenixLetterGrade grade)
    {
        return string.Join(" ", RungAt(title, grade).Folders);
    }

    private static string Folder(string title)
    {
        return Folder(title, PhoenixLetterGrade.AAA);
    }

    [Fact]
    [Trait("Verifies", "TITLE-020")]
    public void OnlyPumbilityTitlesHaveAFolderToSuggest()
    {
        Assert.Null(SuggestedTitleLevel.For(Titled("[BRACKET] LV.1")));
        Assert.Null(SuggestedTitleLevel.For(Titled("BEGINNER")));
        Assert.Null(SuggestedTitleLevel.For(PhoenixTitleList.GetTitleByName("The Master")));
    }

    [Fact]
    public void ASinglesTitleSuggestsASinglesFolderAndADoublesTitleADoublesOne()
    {
        Assert.StartsWith("S", Folder("[S] ADVANCED LV.5"));
        Assert.StartsWith("D", Folder("[D] ADVANCED LV.5"));
    }

    [Fact]
    [Trait("Verifies", "TITLE-020")]
    public void AMergedPoolTitleNamesBothTypesBecauseEitherCanFillIt()
    {
        var rung = RungAt("[P.B] GOLD", PhoenixLetterGrade.AAA);
        Assert.Equal(2, rung.Folders.Count);
        Assert.StartsWith("S", rung.Folders[0]);
        Assert.StartsWith("D", rung.Folders[1]);
    }

    [Fact]
    public void SinglesSuggestALowerFolderThanDoublesForTheSameThreshold()
    {
        var singles = int.Parse(Folder("[S] ADVANCED LV.5")[1..]);
        var doubles = int.Parse(Folder("[D] ADVANCED LV.5")[1..]);
        Assert.Equal(doubles - 1, singles);
    }

    [Fact]
    public void AHarderTitleNeverSuggestsAnEasierFolder()
    {
        var ladder = new[]
        {
            "[S] INTERMEDIATE LV.1", "[S] INTERMEDIATE LV.10", "[S] ADVANCED LV.5",
            "[S] EXPERT LV.1", "[S] EXPERT LV.10", "SINGLE MASTER"
        };
        var levels = ladder.Select(t => int.Parse(Folder(t)[1..])).ToArray();
        Assert.Equal(levels.OrderBy(l => l), levels);
    }

    [Fact]
    [Trait("Verifies", "TITLE-020")]
    public void TheEasiestTitlesBottomOutAtTenRatherThanBelowIt()
    {
        Assert.Equal("S10", Folder("[S] INTERMEDIATE LV.1"));
        Assert.Equal("D10", Folder("[D] INTERMEDIATE LV.1"));
    }

    [Fact]
    [Trait("Verifies", "TITLE-020")]
    public void TheAnswerNamesThePlateItAssumed()
    {
        Assert.Equal(PhoenixPlate.TalentedGame, Suggestion("[S] ADVANCED LV.5").Plate);
    }

    [Fact]
    public void EveryPumbilityTitleGetsAnAnswer()
    {
        var pumbility = Phoenix2TitleList.BuildList().OfType<Phoenix2PumbilityTitle>().ToArray();
        Assert.Equal(70, pumbility.Length);
        Assert.All(pumbility, t => Assert.NotNull(SuggestedTitleLevel.For(t)));
    }

    [Fact]
    public void TheRungsRunBestGradeFirstSoTheLevelsAscend()
    {
        var rungs = Suggestion("[S] ADVANCED LV.1").Rungs;
        Assert.Equal(
            new[] { PhoenixLetterGrade.SSSPlus, PhoenixLetterGrade.SS, PhoenixLetterGrade.AAA },
            rungs.Select(r => r.Grade));

        var levels = rungs.Select(r => int.Parse(r.Folders[0][1..])).ToArray();
        Assert.Equal(levels.OrderBy(l => l), levels);
    }

    [Fact]
    public void PlayingBetterAsksForALowerFolder()
    {
        Assert.Equal("S13", Folder("[S] ADVANCED LV.1", PhoenixLetterGrade.SSSPlus));
        Assert.Equal("S14", Folder("[S] ADVANCED LV.1", PhoenixLetterGrade.SS));
        Assert.Equal("S16", Folder("[S] ADVANCED LV.1", PhoenixLetterGrade.AAA));
    }

    [Fact]
    public void TheBottomRungIsWhatTheDrawerUsedToPrintAlone()
    {
        Assert.Equal("D17", Folder("[D] ADVANCED LV.1", PhoenixLetterGrade.AAA));
        Assert.Equal("S16 D17", Folder("[P.B] GOLD", PhoenixLetterGrade.AAA));
    }

    [Fact]
    [Trait("Verifies", "TITLE-020")]
    public void GradesThatLandOnTheSameFolderMergeIntoOneRung()
    {
        var rungs = Suggestion("[S] INTERMEDIATE LV.10").Rungs;
        Assert.Equal(2, rungs.Count);

        var merged = rungs[0];
        Assert.Equal("S11", Assert.Single(merged.Folders));
        Assert.Equal(PhoenixLetterGrade.SS, merged.Grade);
        Assert.True(merged.OrBetter);

        Assert.Equal("S13", Assert.Single(rungs[1].Folders));
        Assert.False(rungs[1].OrBetter);
    }

    [Fact]
    [Trait("Verifies", "TITLE-020")]
    public void ATitleTheFloorFlattensCollapsesToASingleRung()
    {
        var rungs = Suggestion("[S] INTERMEDIATE LV.1").Rungs;
        var only = Assert.Single(rungs);
        Assert.Equal("S10", Assert.Single(only.Folders));
        Assert.Equal(PhoenixLetterGrade.AAA, only.Grade);
        Assert.True(only.OrBetter);
    }

    [Fact]
    public void NoRungFallsShortAtTheseReferenceGrades()
    {
        foreach (var title in Phoenix2TitleList.BuildList().OfType<Phoenix2PumbilityTitle>())
            Assert.All(SuggestedTitleLevel.For(title)!.Rungs, r => Assert.True(r.Reachable));
    }
}

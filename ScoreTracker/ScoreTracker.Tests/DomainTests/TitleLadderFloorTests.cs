using System.Linq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Models.Titles.XX;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class TitleLadderFloorTests
{
    private static PhoenixTitle Phoenix(string name) => PhoenixTitleList.GetTitleByName(name);

    private static PhoenixTitle Phoenix2(string name) => Phoenix2TitleList.GetTitleByName(name);

    [Fact]
    [Trait("Verifies", "TITLE-006")]
    public void FirstRungOfAPhoenixFolderStartsAtZero()
    {
        Assert.Equal(0, Phoenix("Advanced Lv. 1").CompletionFloor);
    }

    [Theory]
    [InlineData("Advanced Lv. 2", 13000)]
    [InlineData("Advanced Lv. 3", 26000)]
    [InlineData("Expert Lv. 2", 40000)]
    [InlineData("Expert Lv. 10", 3500)]
    [Trait("Verifies", "TITLE-006")]
    public void LaterRungsOfAPhoenixFolderStartAtTheRungBelow(string title, int expectedFloor)
    {
        Assert.Equal(expectedFloor, Phoenix(title).CompletionFloor);
    }

    [Fact]
    [Trait("Verifies", "TITLE-006")]
    public void PhoenixFoldersDoNotLinkToEachOther()
    {
        Assert.Equal(0, Phoenix("Advanced Lv. 4").CompletionFloor);
    }

    [Fact]
    [Trait("Verifies", "TITLE-006")]
    public void PhoenixCoOpTitlesAreOneLadder()
    {
        Assert.Equal(0, Phoenix("[CO-OP] Lv.1").CompletionFloor);
        Assert.Equal(30000, Phoenix("[CO-OP] Lv.2").CompletionFloor);
        Assert.Equal(360000, Phoenix("[CO-OP] MASTER").CompletionFloor);
    }

    [Fact]
    [Trait("Verifies", "TITLE-006")]
    public void EveryPhoenix2PumbilityRungStartsAtTheOneBelowItInItsOwnPool()
    {
        Assert.Equal(0, Phoenix2("[S] INTERMEDIATE LV.1").CompletionFloor);
        Assert.Equal(5000, Phoenix2("[S] INTERMEDIATE LV.2").CompletionFloor);
        Assert.Equal(18900, Phoenix2("SINGLE MASTER").CompletionFloor);
        Assert.Equal(5000, Phoenix2("[D] INTERMEDIATE LV.2").CompletionFloor);
        Assert.Equal(10000, Phoenix2("[P.B] SILVER").CompletionFloor);
    }

    [Fact]
    [Trait("Verifies", "TITLE-006")]
    public void Phoenix2CoOpTitlesAreOneLadder()
    {
        Assert.Equal(0, Phoenix2("[CO-OP] LV.1").CompletionFloor);
        Assert.Equal(1000, Phoenix2("[CO-OP] LV.2").CompletionFloor);
        Assert.Equal(10000, Phoenix2("[CO-OP] ADVANCED").CompletionFloor);
        Assert.Equal(14000, Phoenix2("[CO-OP] MASTER").CompletionFloor);
    }

    [Fact]
    public void Phoenix2SkillTitlesAreNotALadder()
    {
        Assert.Equal(0, Phoenix2("[TWIST S] LV.5").CompletionFloor);
    }

    [Fact]
    [Trait("Verifies", "TITLE-006")]
    public void XxFoldersLinkOnTheirLevelRange()
    {
        var titles = XXTitleList.BuildProgress(Enumerable.Empty<BestXXChartAttempt>())
            .Select(p => p.Title)
            .OfType<XXDifficultyLevelTitle>()
            .ToDictionary(t => (string)t.Name);

        Assert.Equal(0, titles["Advanced LV.5"].CompletionFloor);
        Assert.Equal(20, titles["Advanced LV.6"].CompletionFloor);
        Assert.Equal(40, titles["Advanced LV.7"].CompletionFloor);
        Assert.Equal(0, titles["Advanced LV.8"].CompletionFloor);
    }

    [Fact]
    [Trait("Verifies", "TITLE-006")]
    public void ProgressMeasuresTheClimbBetweenRungs()
    {
        var progress = new PhoenixTitleProgress(Phoenix("Advanced Lv. 2"));
        progress.ApplyDirectProgress(19500);

        Assert.Equal(0.5, progress.PercentComplete, 3);
    }
}

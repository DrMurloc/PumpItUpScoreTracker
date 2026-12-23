using ScoreTracker.Components.Theming;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Theming;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class TitleRailsTests
{
    private static readonly TitleRarityRecord NoRarity =
        new(new Dictionary<Name, int>(), 1000);

    private static IReadOnlyList<TitleSectionRows> Phoenix(ISet<Name>? completed = null)
    {
        var progress = PhoenixTitleList.BuildProgress(
            new Dictionary<Guid, Chart>(), Array.Empty<RecordedPhoenixScore>(),
            completed ?? new HashSet<Name>());
        return TitleRails.Build(progress, NoRarity);
    }

    private static IReadOnlyList<TitleSectionRows> Phoenix2(ISet<Name>? completed = null)
    {
        var progress = Phoenix2TitleList.BuildProgress(
            new Dictionary<Guid, Chart>(), Array.Empty<RecordedPhoenixScore>(),
            completed ?? new HashSet<Name>());
        return TitleRails.Build(progress, NoRarity);
    }

    private static TitleRailRow Rail(IReadOnlyList<TitleSectionRows> sections, string name)
    {
        return sections.SelectMany(s => s.Rails).Single(r => r.Name == (Name)name);
    }

    [Fact]
    [Trait("Verifies", "TITLE-010")]
    public void EveryPhoenixTitleLandsInExactlyOneSection()
    {
        var sections = Phoenix();
        Assert.Equal(213, sections.Sum(s => s.Total));
    }

    [Fact]
    public void EveryPhoenixTwoTitleLandsInExactlyOneSection()
    {
        var sections = Phoenix2();
        Assert.Equal(272, sections.Sum(s => s.Total));
    }

    [Fact]
    [Trait("Verifies", "TITLE-010")]
    public void SectionsRenderInDeclaredOrderAndEmptyOnesDoNotRender()
    {
        var sections = Phoenix().Select(s => s.Section).ToArray();
        Assert.Equal(sections.OrderBy(s => s), sections);
        Assert.DoesNotContain(TitleSection.Plates, Phoenix2().Select(s => s.Section));
    }

    [Fact]
    [Trait("Verifies", "TITLE-010")]
    public void ARailKeepsItsRungOrderRatherThanItsRequirementOrder()
    {
        var advanced = Rail(Phoenix(), "ADVANCED");
        Assert.Equal(Enumerable.Range(1, 10), advanced.Rungs.Select(r => r.Rung));
        Assert.Equal("Advanced Lv. 4", advanced.Rungs[3].Title.Name.ToString());
        Assert.True(advanced.Rungs[2].Title.CompletionRequired > advanced.Rungs[3].Title.CompletionRequired);
    }

    [Fact]
    public void ASkillRailEndsOnItsCapstone()
    {
        var bracket = Rail(Phoenix(), "BRACKET");
        Assert.Equal(11, bracket.Total);
        Assert.Equal("[BRACKET] EXPERT", bracket.Rungs[10].Title.Name.ToString());
    }

    [Fact]
    [Trait("Verifies", "TITLE-011")]
    public void ATitleWithNoRequirementIsOfficialAndNeverPartlyDone()
    {
        var plates = Phoenix().Single(s => s.Section == TitleSection.Plates);
        Assert.All(plates.Rails, rail =>
        {
            Assert.True(rail.Official);
            Assert.All(rail.Rungs, rung =>
            {
                Assert.True(rung.Official);
                Assert.Equal(0, rung.Fraction);
                Assert.NotEqual(RungState.Active, rung.State);
            });
        });
    }

    [Fact]
    public void PhoenixLeavesSkillCapstonesToTheImportWhilePhoenixTwoComputesThem()
    {
        Assert.True(Rail(Phoenix(), "BRACKET").Rungs[10].Official);
        Assert.False(Rail(Phoenix2(), "BRACKET").Rungs[10].Official);
    }

    [Fact]
    [Trait("Verifies", "TITLE-011")]
    public void AnEarnedTitleReadsEarnedEvenThoughOnlyTheImportKnowsIt()
    {
        var sections = Phoenix(new HashSet<Name> { "GOLD MEMBER" });
        var membership = Rail(sections, "MEMBERSHIP");
        Assert.Equal(RungState.Earned, membership.Rungs[0].State);
        Assert.True(membership.Rungs[0].Official);
        Assert.Equal(1, membership.Earned);
    }

    [Fact]
    [Trait("Verifies", "TITLE-018")]
    public void RarityReadsAsThePercentileOfPlayersWhoDoNotHoldIt()
    {
        var rarity = new TitleRarityRecord(
            new Dictionary<Name, int> { [(Name)"The Master"] = 8, [(Name)"Beginner"] = 1000 }, 1000);
        var progress = PhoenixTitleList.BuildProgress(
            new Dictionary<Guid, Chart>(), Array.Empty<RecordedPhoenixScore>(), new HashSet<Name>());
        var sections = TitleRails.Build(progress, rarity);
        var all = sections.SelectMany(s => s.Rails.SelectMany(r => r.Rungs).Concat(s.OneOffs)).ToArray();

        var master = all.Single(r => r.Title.Name == (Name)"The Master");
        var beginner = all.Single(r => r.Title.Name == (Name)"Beginner");

        Assert.Equal(0.008, master.Share, 3);
        Assert.Equal(RarityBand.Prism, master.Band);
        Assert.Equal(RarityBand.Common, beginner.Band);
    }

    [Fact]
    public void ATitleNobodyHoldsIsTheRarestRatherThanAnError()
    {
        var sections = Phoenix();
        var all = sections.SelectMany(s => s.Rails.SelectMany(r => r.Rungs).Concat(s.OneOffs));
        Assert.All(all, rung =>
        {
            Assert.Equal(0, rung.Share);
            Assert.Equal(RarityBand.Prism, rung.Band);
        });
    }

    [Fact]
    [Trait("Verifies", "TITLE-009")]
    public void TheWornTitleIsTheFurthestFolderNotTheBiggestRequirement()
    {
        var sections = Phoenix(new HashSet<Name>
        {
            "Intermediate Lv. 10", "Advanced Lv. 10", "Expert Lv. 1", "Expert Lv. 2", "Expert Lv. 5"
        });

        Assert.Equal("Expert Lv. 5", TitleRails.WornTitle(sections)!.Title.Name.ToString());
    }

    [Fact]
    [Trait("Verifies", "TITLE-009")]
    public void TheWornTitleClimbsThroughTheTiersRatherThanStickingOnTheRichestRail()
    {
        var sections = Phoenix(new HashSet<Name> { "Intermediate Lv. 10", "Advanced Lv. 1" });

        Assert.Equal("Advanced Lv. 1", TitleRails.WornTitle(sections)!.Title.Name.ToString());
    }

    [Fact]
    [Trait("Verifies", "TITLE-009")]
    public void APlayerWithNoProgressionTitleWearsNothingRatherThanTheFirstRung()
    {
        var sections = Phoenix(new HashSet<Name> { "GOLD MEMBER", "ROUGH GAMER (Bronze)" });

        Assert.Null(TitleRails.WornTitle(sections));
    }

    [Fact]
    [Trait("Verifies", "TITLE-009")]
    public void PhoenixTwoWearsItsMergedPoolRungOverEitherPerTypeLadder()
    {
        var sections = Phoenix2(new HashSet<Name> { "[S] EXPERT LV.10", "[D] ADVANCED LV.1", "[P.B] BRONZE" });

        Assert.Equal("[P.B] BRONZE", TitleRails.WornTitle(sections)!.Title.Name.ToString());
    }

    [Fact]
    [Trait("Verifies", "TITLE-009")]
    public void PhoenixTwoFallsBackToThePerTypeLaddersUntilAMergedRungIsHeld()
    {
        var sections = Phoenix2(new HashSet<Name> { "[S] ADVANCED LV.1", "[D] INTERMEDIATE LV.4" });

        Assert.Equal("[S] ADVANCED LV.1", TitleRails.WornTitle(sections)!.Title.Name.ToString());
    }

    [Fact]
    [Trait("Verifies", "TITLE-010")]
    public void PhoenixTwoPoolsSplitIntoABandPerRailUnderProgression()
    {
        var progression = Phoenix2().Single(s => s.Section == TitleSection.Progression);

        Assert.Equal(9, progression.Rails.Count);
        Assert.Equal(70, progression.Total);
        Assert.All(progression.Rails.Where(r => r.Name.ToString().EndsWith("EXPERT")),
            r => Assert.Equal(10, r.Total));
    }

    [Fact]
    [Trait("Verifies", "TITLE-010")]
    public void PhoenixTwoSkillTracksAllLandUnderOneSection()
    {
        var skill = Phoenix2().Single(s => s.Section == TitleSection.Skill);
        Assert.Equal(9, skill.Rails.Count);
        Assert.Single(skill.OneOffs);
        Assert.Equal("SPECIALIST", skill.OneOffs[0].Title.Name.ToString());
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class MixProfilesTests
{
    /// <summary>
    ///     The mixes that predate the profile. Their answers are pinned here as the rule the
    ///     one legacy boolean used to encode, so moving that rule onto the profile cannot change
    ///     a single one of them. A mix added after the profile lists its own expectations.
    /// </summary>
    private static readonly MixEnum[] PreProfileMixes =
    {
        MixEnum.XX, MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.FirstDanceFloor, MixEnum.SecondUltimateRemix,
        MixEnum.ThirdObg, MixEnum.ObgSeasonEvolution, MixEnum.Collection, MixEnum.PerfectCollection, MixEnum.Extra,
        MixEnum.Premiere, MixEnum.Prex, MixEnum.Rebirth, MixEnum.Premiere2, MixEnum.Prex2, MixEnum.Premiere3,
        MixEnum.Prex3, MixEnum.Exceed, MixEnum.Exceed2, MixEnum.Zero, MixEnum.Nx, MixEnum.Nx2, MixEnum.NxAbsolute,
        MixEnum.Fiesta, MixEnum.FiestaEx, MixEnum.Fiesta2, MixEnum.Prime, MixEnum.Prime2, MixEnum.Infinity,
        MixEnum.Pro, MixEnum.Pro2
    };

    public static TheoryData<MixEnum> EveryMix()
    {
        return new TheoryData<MixEnum>(Enum.GetValues<MixEnum>());
    }

    public static TheoryData<MixEnum> EveryPreProfileMix()
    {
        return new TheoryData<MixEnum>(PreProfileMixes);
    }

    [Theory]
    [MemberData(nameof(EveryMix))]
    public void EveryMixHasAProfile(MixEnum mix)
    {
        Assert.NotNull(MixProfiles.For(mix));
    }

    [Fact]
    public void ThePreProfileListNamesEveryMixThatExistedBeforeIt()
    {
        Assert.Equal(31, PreProfileMixes.Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(EveryPreProfileMix))]
    [Trait("Verifies", "WEEKLY-001")]
    public void APreProfileMixAnswersExactlyAsTheLegacyBooleanDid(MixEnum mix)
    {
        var phoenixGeneration = mix is MixEnum.Phoenix or MixEnum.Phoenix2;

        Assert.Equal(!phoenixGeneration, mix.UsesLegacyScoring());
        Assert.Equal(phoenixGeneration, mix.HasPumbility());
        Assert.Equal(phoenixGeneration, mix.HasOfficialBoards());
        Assert.Equal(phoenixGeneration, mix.HasWeeklyBoard());
        Assert.Equal(phoenixGeneration, mix.HasMarchOfMurlocs());
        Assert.Equal(phoenixGeneration, mix.HasPhoenixCalculators());
        Assert.Equal(phoenixGeneration, MixProfiles.For(mix).HasLifebarModel);
        Assert.Equal(phoenixGeneration ? mix : null, MixProfiles.For(mix).OfficialSite);
        Assert.Equal(phoenixGeneration ? AwardSet.PhoenixPlates : AwardSet.None, MixProfiles.For(mix).Awards);
        Assert.Equal(Platform.Pad, MixProfiles.For(mix).Platform);
    }

    [Fact]
    [Trait("Verifies", "PSCALC-003")]
    public void OnlyPhoenix2ReadsTheRecutGradeLadder()
    {
        foreach (var mix in PreProfileMixes)
            Assert.Equal(mix == MixEnum.Phoenix2 ? GradeLadder.Phoenix2 : GradeLadder.Phoenix1,
                MixProfiles.For(mix).GradeLadder);
    }

    [Theory]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "WEEKLY-001")]
    [Trait("Verifies", "CATALOG-002")]
    [Trait("Verifies", "SEASON-001")]
    public void ARiseMixIsPhoenixScoredOnAKeyboardWithNoSiteAndNoPhoenixFeatureButPumbility(MixEnum mix)
    {
        var profile = MixProfiles.For(mix);

        Assert.False(mix.UsesLegacyScoring());
        Assert.True(mix.IsPrimary());
        Assert.Equal(Platform.Keyboard, profile.Platform);
        Assert.Null(profile.OfficialSite);
        Assert.False(mix.HasOfficialSite());
        Assert.False(profile.HasLifebarModel);
        Assert.True(mix.HasPumbility());
        Assert.True(mix.UsesPhoenix2Pumbility());
        Assert.False(mix.HasOfficialBoards());
        Assert.False(mix.HasWeeklyBoard());
        Assert.False(mix.HasMarchOfMurlocs());
        Assert.False(mix.HasPhoenixCalculators());
        Assert.False(mix.HasRecap());
        Assert.False(mix.HasSeasons());
        Assert.Equal("Phoenix2", profile.Art.BubbleFolder);
        Assert.True(profile.Art.HasHalfDoubleBubble);
    }

    [Theory]
    [MemberData(nameof(EveryMix))]
    public void OnlyTheRiseMixesOfferTheScoresWatcher(MixEnum mix)
    {
        // The capture app reads RISE's result screens and nothing else (docs/design/rise.md D26).
        Assert.Equal(mix is MixEnum.Rise or MixEnum.RiseArcade, mix.HasScoresWatcher());
    }

    [Fact]
    [Trait("Verifies", "PSCALC-003")]
    public void RiseGradesOnItsOwnLadderWithMarksAndItsOwnLetters()
    {
        var rise = MixProfiles.For(MixEnum.Rise);
        Assert.Equal(GradeLadder.Rise, rise.GradeLadder);
        Assert.Equal(AwardSet.RiseMarks, rise.Awards);
        Assert.Equal("Rise", rise.Art.ScoreArtFolder);
    }

    [Fact]
    [Trait("Verifies", "PSCALC-003")]
    public void RiseArcadeIsPhoenix2InEverythingButThePlatform()
    {
        var arcade = MixProfiles.For(MixEnum.RiseArcade);
        var phoenix2 = MixProfiles.For(MixEnum.Phoenix2);
        Assert.Equal(phoenix2.GradeLadder, arcade.GradeLadder);
        Assert.Equal(phoenix2.Awards, arcade.Awards);
        Assert.Equal(phoenix2.Art, arcade.Art);
        Assert.Equal(Platform.Keyboard, arcade.Platform);
    }

    [Fact]
    [Trait("Verifies", "CATALOG-001")]
    public void TheRiseMixesSitBetweenTheTwoPhoenixGenerations()
    {
        // The picker lists DisplayOrder descending, newest first: Phoenix 2, Rise, Rise Arcade, Phoenix, XX
        // (owner, 2026-09-22) — so Rise outranks its Arcade Station.
        Assert.True(MixEnum.Phoenix.DisplayOrder() < MixEnum.RiseArcade.DisplayOrder());
        Assert.True(MixEnum.RiseArcade.DisplayOrder() < MixEnum.Rise.DisplayOrder());
        Assert.True(MixEnum.Rise.DisplayOrder() < MixEnum.Phoenix2.DisplayOrder());
        Assert.Equal("Rise Arcade", MixEnum.RiseArcade.GetName());
    }

    [Fact]
    public void ThePhoenixGenerationDrawsItsOwnBubblesAndTheFlatScoreArt()
    {
        Assert.Equal(new MixArt("Phoenix", null, false), MixProfiles.For(MixEnum.Phoenix).Art);
        Assert.Equal(new MixArt("Phoenix2", null, true), MixProfiles.For(MixEnum.Phoenix2).Art);
        Assert.Equal(MixArt.Flat, MixProfiles.For(MixEnum.XX).Art);
        Assert.Equal(MixArt.Flat, MixProfiles.For(MixEnum.Prime2).Art);
    }

    [Fact]
    public void EveryMixDeclaresTheChartTypesItHas()
    {
        foreach (var mix in Enum.GetValues<MixEnum>())
            Assert.NotEmpty(MixProfiles.For(mix).ChartTypes);
    }

    [Fact]
    [Trait("Verifies", "CATALOG-008")]
    public void RiseIsSinglesAndHalfDoublesAndTheArcadeIsSinglesAndDoubles()
    {
        Assert.Equal(new[] { ChartType.Single, ChartType.HalfDouble }, MixProfiles.For(MixEnum.Rise).ChartTypes);
        Assert.Equal(new[] { ChartType.Single, ChartType.Double }, MixProfiles.For(MixEnum.RiseArcade).ChartTypes);
    }

    [Fact]
    [Trait("Verifies", "CATALOG-008")]
    public void RiseOffersSinglesAndDoublesAndNoCoOpFolder()
    {
        Assert.Equal(new[] { ChartTypeCategory.Single, ChartTypeCategory.Double },
            ChartTypeCategories.CategoriesFor(MixEnum.Rise));
        Assert.Equal(new[] { ChartTypeCategory.Single, ChartTypeCategory.Double, ChartTypeCategory.CoOp },
            ChartTypeCategories.CategoriesFor(MixEnum.Phoenix2));
    }

    // The tab is labeled by the one type when a folder holds exactly one of the mix's types:
    // RISE's doubles folder is half-doubles and says so, Phoenix 2's is doubles.
    [Fact]
    public void AFolderKnowsWhichOfTheMixesTypesItHolds()
    {
        Assert.Equal(new[] { ChartType.HalfDouble }, ChartTypeCategory.Double.TypesOn(MixEnum.Rise));
        Assert.Equal(new[] { ChartType.Double }, ChartTypeCategory.Double.TypesOn(MixEnum.Phoenix2));
        Assert.Empty(ChartTypeCategory.CoOp.TypesOn(MixEnum.Rise));
    }

    // D21's window: a play more than 15 minutes from a sitting's plays starts a new one, and a
    // sitting with nothing arriving for 15 minutes closes (docs/design/rise.md §12).
    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [Trait("Verifies", "PLAYAPI-016")]
    public void APadMixSitsOnFifteenMinutes(MixEnum mix)
    {
        Assert.Equal(TimeSpan.FromMinutes(15), MixProfiles.For(mix).SittingWindow);
    }

    // D25 (owner, 2026-09-26): on RISE the capture app closes a sitting, and 4 quiet hours are only
    // the fallback for one that never got to.
    [Theory]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "PLAYAPI-016")]
    public void ARiseSittingWaitsOutFourHours(MixEnum mix)
    {
        Assert.Equal(TimeSpan.FromHours(4), MixProfiles.For(mix).SittingWindow);
    }

    // The legacy line is declared as the superset rather than guessed per mix; the picker hides
    // a folder with no charts in it.
    [Fact]
    [Trait("Verifies", "CATALOG-008")]
    public void TheLegacyLineDeclaresEveryTypeTheSeriesHasHad()
    {
        Assert.Contains(ChartType.HalfDouble, MixProfiles.For(MixEnum.Infinity).ChartTypes);
        Assert.Contains(ChartType.SinglePerformance, MixProfiles.For(MixEnum.XX).ChartTypes);
        Assert.DoesNotContain(ChartType.HalfDouble, MixProfiles.For(MixEnum.Phoenix2).ChartTypes);
    }
}

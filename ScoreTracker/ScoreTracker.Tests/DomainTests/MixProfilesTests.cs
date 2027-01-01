using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class MixProfilesTests
{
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

    [Theory]
    [Trait("Verifies", "MIXKIT-006")]
    [InlineData(MixEnum.FirstDanceFloor, "1st", "1st")]
    [InlineData(MixEnum.SecondUltimateRemix, "2nd", "2nd")]
    [InlineData(MixEnum.ThirdObg, "3rd", "3rd")]
    [InlineData(MixEnum.ObgSeasonEvolution, "O.B.G SE", "S.E.")]
    [InlineData(MixEnum.Collection, "Collection", "Coll.")]
    [InlineData(MixEnum.PerfectCollection, "Perfect", "Perf.")]
    [InlineData(MixEnum.Premiere, "Premiere", "Prem.")]
    [InlineData(MixEnum.Prex, "Prex", "Prex")]
    [InlineData(MixEnum.Rebirth, "Rebirth", "Reb.")]
    [InlineData(MixEnum.Premiere2, "Premiere 2", "Prem. 2")]
    [InlineData(MixEnum.Prex2, "Prex 2", "Prex 2")]
    [InlineData(MixEnum.Premiere3, "Premiere 3", "Prem. 3")]
    [InlineData(MixEnum.Prex3, "Prex 3", "Prex 3")]
    [InlineData(MixEnum.Nx, "NX", "NX")]
    [InlineData(MixEnum.Nx2, "NX2", "NX2")]
    [InlineData(MixEnum.NxAbsolute, "NXA", "NXA")]
    [InlineData(MixEnum.FiestaEx, "Fiesta EX", "EX")]
    [InlineData(MixEnum.RiseArcade, "Rise Arcade", "Arcade")]
    [InlineData(MixEnum.Extra, "Extra", "Extra")]
    [InlineData(MixEnum.Phoenix2, "Phoenix 2", "Phoenix 2")]
    public void EachMixHasOneShortNameAndOneShorterOne(MixEnum mix, string shortName, string shorterName)
    {
        Assert.Equal((shortName, shorterName), (mix.GetShortName(), mix.GetShorterName()));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-006")]
    public void NoTwoMixesShareAShortNameAndFiveOfThemStandBesideTheMainLine()
    {
        var mixes = Enum.GetValues<MixEnum>();

        Assert.Equal(mixes.Length, mixes.Select(mix => mix.GetShortName()).Distinct().Count());
        Assert.Equal(mixes.Length, mixes.Select(mix => mix.GetShorterName()).Distinct().Count());
        Assert.Equal([MixEnum.Infinity, MixEnum.Pro, MixEnum.Pro2, MixEnum.Rise, MixEnum.RiseArcade], mixes.Where(mix => mix.IsBesideTheMainLine()).Order());
        Assert.Equal(MixEnum.Prex3, mixes.Where(mix => mix.HasTheOldScale()).MaxBy(mix => mix.DisplayOrder()));
        Assert.Equal(14, mixes.Count(mix => mix.HasTheOldScale()));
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
    [Trait("Verifies", "DAILY-001")]
    [Trait("Verifies", "CATALOG-002")]
    [Trait("Verifies", "SEASON-001")]
    public void ARiseMixIsPhoenixScoredOnAKeyboardWithNoSiteAndNoPhoenixFeatureButPumbilityAndTheBoards(MixEnum mix)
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
        Assert.True(mix.HasWeeklyBoard());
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
        Assert.Equal(mix is MixEnum.Rise or MixEnum.RiseArcade, mix.HasScoresWatcher());
    }

    [Theory]
    [MemberData(nameof(EveryMix))]
    public void OnlyPhoenixKeepsTheChabalaTierList(MixEnum mix)
    {
        Assert.Equal(mix == MixEnum.Phoenix, mix.HasChabalaTierList());
    }

    [Theory]
    [MemberData(nameof(EveryMix))]
    public void OnlyPhoenix2ComparesWithPhoenix1AndHasSongsThatNeedALinkedRiseAccount(MixEnum mix)
    {
        Assert.Equal(mix == MixEnum.Phoenix2, mix.HasPhoenix1Carryover());
        Assert.Equal(mix == MixEnum.Phoenix2, mix.HasRiseLink());
    }

    [Theory]
    [MemberData(nameof(EveryMix))]
    [Trait("Verifies", "TITLE-001")]
    public void AMixHasTitlesWhereTheSiteHasAListOfThem(MixEnum mix)
    {
        Assert.Equal(TitleLists.For(mix) != null || mix == MixEnum.XX, mix.HasTitles());
    }

    [Theory]
    [MemberData(nameof(EveryMix))]
    [Trait("Verifies", "RANKINGS-014")]
    public void OnlyAMixWithOfficialBoardsHasARankingDepthAndEachItsOwn(MixEnum mix)
    {
        int? depth = mix switch
        {
            MixEnum.Phoenix2 => 7000,
            MixEnum.Phoenix => 1000,
            _ => null
        };

        Assert.Equal(depth, MixProfiles.For(mix).OfficialRankingDepth);
        Assert.Equal(mix.HasOfficialBoards(), depth != null);
    }

    [Theory]
    [MemberData(nameof(EveryMix))]
    public void OnlyAMixWithOfficialBoardsSaysHowManyRowsAChartsHas(MixEnum mix)
    {
        int? rows = mix switch
        {
            MixEnum.Phoenix2 => 300,
            MixEnum.Phoenix => 100,
            _ => null
        };

        Assert.Equal(rows, MixProfiles.For(mix).OfficialChartBoardDepth);
        Assert.Equal(mix.HasOfficialBoards(), rows != null);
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

    [Fact]
    public void AFolderKnowsWhichOfTheMixesTypesItHolds()
    {
        Assert.Equal(new[] { ChartType.HalfDouble }, ChartTypeCategory.Double.TypesOn(MixEnum.Rise));
        Assert.Equal(new[] { ChartType.Double }, ChartTypeCategory.Double.TypesOn(MixEnum.Phoenix2));
        Assert.Empty(ChartTypeCategory.CoOp.TypesOn(MixEnum.Rise));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [Trait("Verifies", "PLAYAPI-016")]
    public void APadMixSitsOnFifteenMinutes(MixEnum mix)
    {
        Assert.Equal(TimeSpan.FromMinutes(15), MixProfiles.For(mix).SittingWindow);
    }

    [Theory]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "PLAYAPI-016")]
    public void ARiseSittingWaitsOutFourHours(MixEnum mix)
    {
        Assert.Equal(TimeSpan.FromHours(4), MixProfiles.For(mix).SittingWindow);
    }

    [Fact]
    [Trait("Verifies", "CATALOG-008")]
    public void TheLegacyLineDeclaresEveryTypeTheSeriesHasHad()
    {
        Assert.Contains(ChartType.HalfDouble, MixProfiles.For(MixEnum.Infinity).ChartTypes);
        Assert.Contains(ChartType.SinglePerformance, MixProfiles.For(MixEnum.XX).ChartTypes);
        Assert.DoesNotContain(ChartType.HalfDouble, MixProfiles.For(MixEnum.Phoenix2).ChartTypes);
    }
}

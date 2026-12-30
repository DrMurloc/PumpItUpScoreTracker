using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class ChartVerdictServiceTests
{
    private static ChartVerdictInputs Inputs(
        TierListCategory? passTier = null,
        TierListCategory? scoreTier = null,
        IReadOnlyDictionary<ParagonLevel, double>? letters = null,
        IReadOnlyList<LevelAverage>? averages = null,
        IReadOnlyList<LevelPasses>? passes = null,
        IReadOnlyList<PhoenixPlate>? plates = null,
        int? medianClearScore = null,
        int scoresTracked = 0,
        int passCount = 0,
        IReadOnlyDictionary<string, BadgeEvidence>? badges = null,
        double? tensionFraction = null,
        MixEnum currentMix = MixEnum.Phoenix,
        MixEnum debutMix = MixEnum.Phoenix,
        IReadOnlyList<MixLevel>? mixLevels = null,
        CruxEvidence? crux = null,
        IReadOnlyDictionary<MixEnum, VersionStamp>? mixReleases = null)
    {
        passes ??= (averages ?? Array.Empty<LevelAverage>())
            .Select(a => new LevelPasses(a.Level, PopulatedBucket))
            .ToArray();
        return new ChartVerdictInputs(passTier, scoreTier, letters, averages ?? Array.Empty<LevelAverage>(),
            passes, plates ?? Array.Empty<PhoenixPlate>(), medianClearScore,
            scoresTracked, passCount, badges ?? new Dictionary<string, BadgeEvidence>(), tensionFraction,
            currentMix, debutMix, mixLevels ?? Array.Empty<MixLevel>(), crux, mixReleases);
    }

    private const int PopulatedBucket = 40;

    [Fact]
    [Trait("Verifies", "CSTATS-012")]
    public void PassVsScoreFiresWhenEitherTierLeavesMedium()
    {
        var facets = ChartVerdictService.ComputeFacets(
            Inputs(passTier: TierListCategory.VeryHard, scoreTier: TierListCategory.Medium));

        var verdict = facets.OfType<PassVsScoreVerdict>().Single();
        Assert.Equal(TierListCategory.VeryHard, verdict.PassTier);
        Assert.Equal(TierListCategory.Medium, verdict.ScoreTier);
    }

    [Fact]
    [Trait("Verifies", "CSTATS-012")]
    public void PassVsScoreStaysSilentWhenBothMediumOrEitherUnrecorded()
    {
        Assert.Empty(ChartVerdictService
            .ComputeFacets(Inputs(passTier: TierListCategory.Medium, scoreTier: TierListCategory.Medium))
            .OfType<PassVsScoreVerdict>());
        Assert.Empty(ChartVerdictService
            .ComputeFacets(Inputs(passTier: TierListCategory.VeryHard, scoreTier: TierListCategory.Unrecorded))
            .OfType<PassVsScoreVerdict>());
        Assert.Empty(ChartVerdictService
            .ComputeFacets(Inputs(passTier: TierListCategory.VeryHard))
            .OfType<PassVsScoreVerdict>());
    }

    [Fact]
    [Trait("Verifies", "CSTATS-011")]
    public void LetterWallPicksTheSteepestAdjacentJump()
    {
        var facets = ChartVerdictService.ComputeFacets(Inputs(letters: new Dictionary<ParagonLevel, double>
        {
            [ParagonLevel.AA] = 0.2,
            [ParagonLevel.SS] = 0.4,
            [ParagonLevel.SSS] = 0.75
        }));

        var wall = facets.OfType<LetterWallVerdict>().Single();
        Assert.Equal(ParagonLevel.SSS, wall.WallGrade);
        Assert.Equal(0.35, wall.PercentileJump, 1e-9);
    }

    [Fact]
    [Trait("Verifies", "CSTATS-011")]
    public void LetterWallStaysSilentBelowTheJumpThreshold()
    {
        var facets = ChartVerdictService.ComputeFacets(Inputs(letters: new Dictionary<ParagonLevel, double>
        {
            [ParagonLevel.AA] = 0.3,
            [ParagonLevel.SS] = 0.5,
            [ParagonLevel.SSS] = 0.7
        }));

        Assert.Empty(facets.OfType<LetterWallVerdict>());
    }

    [Fact]
    [Trait("Verifies", "CSTATS-010")]
    public void YieldKneeFindsTheFirstLevelAveragingSsPlus()
    {
        var facets = ChartVerdictService.ComputeFacets(Inputs(averages: new[]
        {
            new LevelAverage(20, 940_000),
            new LevelAverage(21, 960_000),
            new LevelAverage(22, 978_000),
            new LevelAverage(23, 990_000)
        }));

        Assert.Equal(22, facets.OfType<YieldKneeVerdict>().Single().KneeLevel);
    }

    [Fact]
    [Trait("Verifies", "CSTATS-010")]
    public void OneStrayPasserFarBelowTheFolderIsNotWhereScoresOpenUp()
    {
        var facets = ChartVerdictService.ComputeFacets(Inputs(
            averages: new[]
            {
                new LevelAverage(12, 985_000),
                new LevelAverage(20, 940_000),
                new LevelAverage(21, 960_000),
                new LevelAverage(22, 978_000)
            },
            passes: new[]
            {
                new LevelPasses(12, 1),
                new LevelPasses(20, 40),
                new LevelPasses(21, 55),
                new LevelPasses(22, 70)
            }));

        Assert.Equal(22, facets.OfType<YieldKneeVerdict>().Single().KneeLevel);
    }

    [Fact]
    [Trait("Verifies", "CSTATS-010")]
    public void AThinBucketCanDelayTheKneeButNeverInventOne()
    {
        var facets = ChartVerdictService.ComputeFacets(Inputs(
            averages: new[] { new LevelAverage(20, 940_000), new LevelAverage(21, 950_000) },
            passes: new[] { new LevelPasses(20, 40), new LevelPasses(21, 40) }));

        Assert.Empty(facets.OfType<YieldKneeVerdict>());
    }

    [Fact]
    [Trait("Verifies", "CSTATS-010")]
    public void YieldKneeStaysSilentWhenTheCurveStartsAboveOrNeverArrives()
    {
        Assert.Empty(ChartVerdictService.ComputeFacets(Inputs(averages: new[]
        {
            new LevelAverage(24, 980_000),
            new LevelAverage(25, 990_000)
        })).OfType<YieldKneeVerdict>());
        Assert.Empty(ChartVerdictService.ComputeFacets(Inputs(averages: new[]
        {
            new LevelAverage(20, 900_000),
            new LevelAverage(21, 930_000)
        })).OfType<YieldKneeVerdict>());
    }

    [Fact]
    [Trait("Verifies", "CSTATS-009")]
    public void PassBandReportsTheInterquartileLevels()
    {
        var facets = ChartVerdictService.ComputeFacets(Inputs(passes: new[]
        {
            new LevelPasses(20, 5),
            new LevelPasses(21, 10),
            new LevelPasses(22, 5)
        }));

        var band = facets.OfType<PassBandVerdict>().Single();
        Assert.Equal(20, band.LowerLevel);
        Assert.Equal(21, band.UpperLevel);
    }

    [Fact]
    [Trait("Verifies", "CSTATS-009")]
    public void PassBandStaysSilentUnderTwentyPasses()
    {
        var facets = ChartVerdictService.ComputeFacets(Inputs(passes: new[] { new LevelPasses(20, 19) }));

        Assert.Empty(facets.OfType<PassBandVerdict>());
    }

    [Fact]
    [Trait("Verifies", "CSTATS-014")]
    public void PlateResidualReportsStepsAgainstTheExpectedPlate()
    {
        var facets = ChartVerdictService.ComputeFacets(Inputs(
            plates: Enumerable.Repeat(PhoenixPlate.RoughGame, 50).ToArray(),
            medianClearScore: 975_000));

        Assert.Equal(-3, facets.OfType<PlateResidualVerdict>().Single().StepsVsExpected);
    }

    [Fact]
    [Trait("Verifies", "CSTATS-014")]
    public void PlateResidualStaysSilentBelowFiftyClearsOrWithinOneStep()
    {
        Assert.Empty(ChartVerdictService.ComputeFacets(Inputs(
                plates: Enumerable.Repeat(PhoenixPlate.RoughGame, 49).ToArray(), medianClearScore: 975_000))
            .OfType<PlateResidualVerdict>());
        Assert.Empty(ChartVerdictService.ComputeFacets(Inputs(
                plates: Enumerable.Repeat(PhoenixPlate.MarvelousGame, 50).ToArray(), medianClearScore: 975_000))
            .OfType<PlateResidualVerdict>());
    }

    [Fact]
    public void StyleFingerprintTakesTheTopTwoQualifyingSkillsAndTheSustainedFlag()
    {
        var facets = ChartVerdictService.ComputeFacets(Inputs(
            badges: new Dictionary<string, BadgeEvidence>
            {
                ["sustained"] = new("sustained", "Sustained", 0.5),
                ["anchor_run"] = new("anchor_run", "Anchor Runs", 0.3),
                ["bursty"] = new("bursty", "Bursty", 0.1)
            },
            tensionFraction: 0.7));

        var fingerprint = facets.OfType<StyleFingerprintVerdict>().Single();
        Assert.Equal(new[] { "sustained", "anchor_run" }, fingerprint.TopBadges.Select(b => b.Badge).ToArray());
        Assert.Equal("Anchor Runs", fingerprint.TopBadges[1].DisplayName);
        Assert.True(fingerprint.IsSustained);
    }

    [Fact]
    public void StyleFingerprintStaysSilentWhenNoBadgeClearsTheCoverageBar()
    {
        var facets = ChartVerdictService.ComputeFacets(Inputs(
            badges: new Dictionary<string, BadgeEvidence>
                { ["sustained"] = new("sustained", "Sustained", 0.2) },
            tensionFraction: 0.9));

        Assert.Empty(facets.OfType<StyleFingerprintVerdict>());
    }

    [Fact]
    public void TheCruxSpeaksWhenItClearsThePrintedLevelAndPlacesItself()
    {
        var facets = ChartVerdictService.ComputeFacets(Inputs(
            crux: new CruxEvidence(new[] { new BadgeEvidence("anchor_run", "Anchor Runs", 0.4) },
                1.3, 0.82, 19)));

        var crux = facets.OfType<CruxVerdict>().Single();
        Assert.Equal("Anchor Runs", crux.Badges.Single().DisplayName);
        Assert.Equal(CruxPlacement.Closing, crux.Placement);
        Assert.Equal(19, crux.DurationSeconds);
    }

    [Theory]
    [InlineData(0.2)]
    [InlineData(-1.0)]
    public void ACruxThatDoesNotClearThePrintedLevelStaysSilent(double peakiness)
    {
        var facets = ChartVerdictService.ComputeFacets(Inputs(
            crux: new CruxEvidence(new[] { new BadgeEvidence("run", "Runs", 0.5) }, peakiness, 0.8, 20)));

        Assert.Empty(facets.OfType<CruxVerdict>());
    }

    [Fact]
    public void ACruxWithNoMeasuredPeakinessStaysSilent()
    {
        var facets = ChartVerdictService.ComputeFacets(Inputs(
            crux: new CruxEvidence(new[] { new BadgeEvidence("run", "Runs", 0.5) }, null, 0.8, 20)));

        Assert.Empty(facets.OfType<CruxVerdict>());
    }

    [Theory]
    [InlineData(0.1, CruxPlacement.Opening)]
    [InlineData(0.5, CruxPlacement.Middle)]
    [InlineData(0.9, CruxPlacement.Closing)]
    public void ThePlacementQuantizesWhereTheCruxSits(double position, CruxPlacement expected)
    {
        var facets = ChartVerdictService.ComputeFacets(Inputs(
            crux: new CruxEvidence(new[] { new BadgeEvidence("run", "Runs", 0.5) }, 1.1, position, 12)));

        Assert.Equal(expected, facets.OfType<CruxVerdict>().Single().Placement);
    }

    [Fact]
    [Trait("Verifies", "CSTATS-016")]
    public void HistoryFiresOnAForeignDebutOrALevelChange()
    {
        var foreignDebut = ChartVerdictService.ComputeFacets(Inputs(debutMix: MixEnum.XX,
            mixLevels: new[] { new MixLevel(MixEnum.XX, 19), new MixLevel(MixEnum.Phoenix, 19) }));
        var verdict = foreignDebut.OfType<HistoryVerdict>().Single();
        Assert.Equal(MixEnum.XX, verdict.DebutMix);
        Assert.Equal(2, verdict.Levels.Count);

        var levelChange = ChartVerdictService.ComputeFacets(Inputs(
            mixLevels: new[] { new MixLevel(MixEnum.Phoenix, 19), new MixLevel(MixEnum.Phoenix2, 20) }));
        Assert.Single(levelChange.OfType<HistoryVerdict>());

        var unchanged = ChartVerdictService.ComputeFacets(Inputs(
            mixLevels: new[] { new MixLevel(MixEnum.Phoenix, 20) }));
        Assert.Empty(unchanged.OfType<HistoryVerdict>());
    }

    [Fact]
    [Trait("Verifies", "CSTATS-017")]
    public void HistoryCarriesEachMixsPatchStamp()
    {
        var stamp = new VersionStamp(MixEnum.Phoenix2, "1.00.0", new DateOnly(2026, 7, 9), 10);
        var facets = ChartVerdictService.ComputeFacets(Inputs(currentMix: MixEnum.Phoenix2,
            mixLevels: new[] { new MixLevel(MixEnum.Phoenix, 19), new MixLevel(MixEnum.Phoenix2, 20, stamp) }));

        var history = facets.OfType<HistoryVerdict>().Single();
        Assert.Null(history.Levels[0].AddedIn);
        Assert.Equal(stamp, history.Levels[1].AddedIn);
    }

    [Fact]
    [Trait("Verifies", "CSTATS-017")]
    public void HistoryEventsAreTheDebutAndEveryRerateAndNothingElse()
    {
        var facets = ChartVerdictService.ComputeFacets(Inputs(currentMix: MixEnum.Phoenix2, debutMix: MixEnum.XX,
            mixLevels: new[]
            {
                new MixLevel(MixEnum.XX, 19), new MixLevel(MixEnum.Phoenix, 20), new MixLevel(MixEnum.Phoenix2, 20)
            }));

        var events = facets.OfType<HistoryVerdict>().Single().Events;

        Assert.Equal(
            new[] { (MixEnum.XX, ChartHistoryEventKind.Debuted, 19, 0), (MixEnum.Phoenix, ChartHistoryEventKind.Rerated, 20, 1) },
            events.Select(e => (e.Mix, e.Kind, e.Level!.Value, e.Delta)).ToArray());
    }

    [Fact]
    [Trait("Verifies", "CSTATS-017")]
    public void AMissingRemovalEraMixIsARemovalAtItsReleaseAndTheReturnIsARevival()
    {
        var xxRelease = new VersionStamp(MixEnum.XX, "1.00.0", new DateOnly(2019, 1, 7), 1);
        var back = new VersionStamp(MixEnum.Phoenix2, "1.00.0", new DateOnly(2026, 7, 9), 1);
        var facets = ChartVerdictService.ComputeFacets(Inputs(currentMix: MixEnum.Phoenix2, debutMix: MixEnum.Prime2,
            mixLevels: new[] { new MixLevel(MixEnum.Prime2, 19), new MixLevel(MixEnum.Phoenix2, 18, back) },
            mixReleases: new Dictionary<MixEnum, VersionStamp> { [MixEnum.XX] = xxRelease }));

        var events = facets.OfType<HistoryVerdict>().Single().Events;

        Assert.Equal(3, events.Count);
        Assert.Equal((MixEnum.XX, ChartHistoryEventKind.Removed, xxRelease), (events[1].Mix, events[1].Kind, events[1].Stamp));
        Assert.Null(events[1].Level);
        Assert.Equal((MixEnum.Phoenix2, ChartHistoryEventKind.Revived, 18, -1, back),
            (events[2].Mix, events[2].Kind, events[2].Level, events[2].Delta, events[2].Stamp));
    }

    [Fact]
    [Trait("Verifies", "CSTATS-017")]
    public void ARowThatArrivedInAPatchIsARemovalAtTheReleaseAndARevivalAtThePatch()
    {
        var launch = new VersionStamp(MixEnum.Phoenix, "1.00.0", new DateOnly(2023, 7, 4), 100);
        var patch = new VersionStamp(MixEnum.Phoenix, "2.00.0", new DateOnly(2024, 5, 27), 200);
        var facets = ChartVerdictService.ComputeFacets(Inputs(currentMix: MixEnum.Phoenix, debutMix: MixEnum.XX,
            mixLevels: new[]
            {
                new MixLevel(MixEnum.XX, 13), new MixLevel(MixEnum.Phoenix, 12, patch), new MixLevel(MixEnum.Phoenix2, 13)
            },
            mixReleases: new Dictionary<MixEnum, VersionStamp> { [MixEnum.Phoenix] = launch }));

        var events = facets.OfType<HistoryVerdict>().Single().Events;

        Assert.Equal(
            new[]
            {
                ChartHistoryEventKind.Debuted, ChartHistoryEventKind.Removed, ChartHistoryEventKind.Revived,
                ChartHistoryEventKind.Rerated
            },
            events.Select(e => e.Kind).ToArray());
        Assert.Equal(launch, events[1].Stamp);
        Assert.Equal((patch, 12, -1), (events[2].Stamp, events[2].Level, events[2].Delta));
        Assert.Equal((MixEnum.Phoenix2, 13, 1), (events[3].Mix, events[3].Level, events[3].Delta));
    }

    [Fact]
    [Trait("Verifies", "CSTATS-017")]
    public void AGapInALegacyCatalogIsSilence()
    {
        var facets = ChartVerdictService.ComputeFacets(Inputs(currentMix: MixEnum.Phoenix2, debutMix: MixEnum.Exceed2,
            mixLevels: new[]
            {
                new MixLevel(MixEnum.Exceed2, 20), new MixLevel(MixEnum.Zero, 19), new MixLevel(MixEnum.Nx2, 19),
                new MixLevel(MixEnum.Fiesta, 19), new MixLevel(MixEnum.Prime2, 19), new MixLevel(MixEnum.XX, 19),
                new MixLevel(MixEnum.Phoenix, 19), new MixLevel(MixEnum.Phoenix2, 19)
            }));

        var events = facets.OfType<HistoryVerdict>().Single().Events;

        Assert.Equal(new[] { (MixEnum.Exceed2, ChartHistoryEventKind.Debuted), (MixEnum.Zero, ChartHistoryEventKind.Rerated) },
            events.Select(e => (e.Mix, e.Kind)).ToArray());
    }

    [Fact]
    [Trait("Verifies", "CSTATS-001")]
    public void PopulationIsAlwaysPresentAndAlwaysLast()
    {
        var sparse = ChartVerdictService.ComputeFacets(Inputs());
        var population = Assert.IsType<PopulationVerdict>(Assert.Single(sparse));
        Assert.Equal(0, population.ScoresTracked);
        Assert.Equal(0, population.PassRate);

        var counted = ChartVerdictService.ComputeFacets(Inputs(scoresTracked: 115, passCount: 71));
        var rate = counted.OfType<PopulationVerdict>().Single();
        Assert.Equal(115, rate.ScoresTracked);
        Assert.Equal(71 / 115.0, rate.PassRate, 1e-9);
    }

    [Theory]
    [Trait("Verifies", "CSTATS-019")]
    [InlineData(MixEnum.Phoenix2, PhoenixLetterGrade.SSPlus)]
    [InlineData(MixEnum.Rise, PhoenixLetterGrade.SS)]
    public void ThePassesAreCountedByTheGradeTheyEarnOnTheMix(MixEnum mix, PhoenixLetterGrade grade)
    {
        var population = ChartVerdictService.ComputeFacets(Inputs(currentMix: mix) with { PassingScores = [985_000, 989_000, 962_000] }).OfType<PopulationVerdict>().Single();

        Assert.Equal((2, 3), (population.PassesByGrade[grade], population.PassesByGrade.Values.Sum()));
    }

    [Fact]
    [Trait("Verifies", "CSTATS-013")]
    public void FacetsArriveInSalienceOrder()
    {
        var facets = ChartVerdictService.ComputeFacets(Inputs(
            passTier: TierListCategory.VeryHard,
            scoreTier: TierListCategory.Easy,
            letters: new Dictionary<ParagonLevel, double> { [ParagonLevel.SS] = 0.4, [ParagonLevel.SSS] = 0.8 },
            averages: new[] { new LevelAverage(20, 900_000), new LevelAverage(22, 980_000) },
            passes: new[] { new LevelPasses(20, 25), new LevelPasses(22, 25) },
            plates: Enumerable.Repeat(PhoenixPlate.RoughGame, 50).ToArray(),
            medianClearScore: 975_000,
            scoresTracked: 115,
            passCount: 71,
            badges: new Dictionary<string, BadgeEvidence>
                { ["sustained"] = new("sustained", "Sustained", 0.5) },
            tensionFraction: 0.7,
            crux: new CruxEvidence(new[] { new BadgeEvidence("anchor_run", "Anchor Runs", 0.4) }, 1.2, 0.8, 19),
            debutMix: MixEnum.XX,
            mixLevels: new[] { new MixLevel(MixEnum.XX, 19), new MixLevel(MixEnum.Phoenix, 20) }));

        Assert.Equal(new[]
        {
            typeof(PassVsScoreVerdict), typeof(LetterWallVerdict), typeof(YieldKneeVerdict),
            typeof(StyleFingerprintVerdict), typeof(CruxVerdict), typeof(PassBandVerdict),
            typeof(PlateResidualVerdict),
            typeof(HistoryVerdict), typeof(PopulationVerdict)
        }, facets.Select(f => f.GetType()).ToArray());
    }
}

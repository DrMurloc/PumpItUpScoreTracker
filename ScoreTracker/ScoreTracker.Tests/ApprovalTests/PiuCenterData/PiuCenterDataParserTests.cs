using System;
using System.IO;
using System.Linq;
using ScoreTracker.Data.Apis;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.ApprovalTests;

public sealed class PiuCenterDataParserTests
{
    private static readonly string FixtureRoot = Path.Combine(
        AppContext.BaseDirectory, "ApprovalTests", "PiuCenterData", "Fixtures");

    private static string Fixture(string name)
    {
        return File.ReadAllText(Path.Combine(FixtureRoot, name));
    }

    [Fact]
    [Trait("Verifies", "PIUC-005")]
    public void ChartTableParsesRowsAcrossAllPacksAndKeyVariants()
    {
        var table = PiuCenterDataParser.ParseChartTable(Fixture("chart-table.sample.json"));

        Assert.Equal(20, table.Count);
        Assert.Equal(13, table.Select(l => l.Pack).Distinct().Count());
        foreach (var variant in new[] { "ARCADE", "REMIX", "SHORTCUT", "FULLSONG", "HALFDOUBLE_ARCADE" })
            Assert.Contains(table, l => l.Variant == variant);

        var slam = table.Single(l => l.ExternalKey == "Slam_-_Novasonic_S7_ARCADE");
        Assert.Equal(ChartType.Single, slam.Type);
        Assert.Equal(7, slam.Level);
        Assert.Equal("S.E.~EXTRA", slam.Pack);
        Assert.Equal(new[] { "jump", "doublestep", "twists" }, slam.TopSkills);
        Assert.Equal(4.4m, slam.Nps);
        Assert.Equal("8th notes @ 132 bpm", slam.BpmInfo);
        Assert.Equal(5m, slam.SustainTime);
        Assert.Equal(5m, slam.TimeUnderTension);

        var tribe = table.Single(l => l.ExternalKey == "Tribe_Attacker_-_Hi-G_D10_HALFDOUBLE_ARCADE");
        Assert.Equal(ChartType.Double, tribe.Type);
        Assert.Equal(10, tribe.Level);
        Assert.Equal("HALFDOUBLE_ARCADE", tribe.Variant);
    }

    [Fact]
    [Trait("Verifies", "PIUC-010")]
    public void ChartPageParsesSkillSummaryAndSegmentBadgeTallies()
    {
        var page = PiuCenterDataParser.ParseChartPage("Repentance_-_Abel_D20_ARCADE", Fixture("chart-page_Repentance_D20.json"));

        Assert.NotNull(page);
        Assert.Equal(new[] { "bracket_drill", "bracket_run", "bracket" }, page!.SkillSummary);
        Assert.Equal(8, page.SegmentCount);
        Assert.Equal(4, page.SegmentSkillCounts["twist_90"]);
        Assert.Equal(3, page.SegmentSkillCounts["bracket_jump"]);
        Assert.Equal(2, page.RareSkillCounts["bracket drill-5"]);
        Assert.False(page.LastSegmentIsPeak);
        Assert.Equal(12.0m, page.Nps);
        Assert.Equal("D20", page.SordChartLevel);
    }

    [Theory]
    [InlineData("chart-page_Slam_S7.json", "Slam_-_Novasonic_S7_ARCADE", 251, 0, 0)]
    [InlineData("chart-page_Repentance_D20.json", "Repentance_-_Abel_D20_ARCADE", 577, 70, 481)]
    [InlineData("chart-page_TribeAttacker_D10HD.json", "Tribe_Attacker_-_Hi-G_D10_HALFDOUBLE_ARCADE", 294, 14, 78)]
    [InlineData("chart-page_UglyDee_D17.json", "Ugly_Dee_-_Banya_Production_D17_ARCADE", 0, 53, 74)]
    [Trait("Verifies", "PIUC-010")]
    public void ChartPageCountsTapRowsHoldRowsAndTheirTickSum(string fixture, string key,
        int tapRows, int holdRows, int holdTickSum)
    {
        var page = PiuCenterDataParser.ParseChartPage(key, Fixture(fixture));

        Assert.NotNull(page);
        Assert.Equal(tapRows, page!.TapRows);
        Assert.Equal(holdRows, page.HoldRows);
        Assert.Equal(holdTickSum, page.HoldTickSum);
    }

    [Fact]
    [Trait("Verifies", "PIUC-011")]
    public void ChartPageReadsTheCruxSegmentAndPlacesItInTheChart()
    {
        var page = PiuCenterDataParser.ParseChartPage("Repentance_-_Abel_D20_ARCADE", Fixture("chart-page_Repentance_D20.json"));

        var crux = Assert.IsType<PiuCenterCrux>(page!.Crux);
        Assert.Equal(20.28m, crux.Level);
        Assert.Equal(0.28m, crux.Peakiness);
        Assert.Equal(0.7308m, crux.Position);
        Assert.Equal(9.125m, crux.Duration);
        Assert.Equal(7.1m, crux.Enps);
        Assert.Equal(new[] { "drill", "bracket_run", "bracket_drill" }, crux.Badges);
    }

    [Theory]
    [InlineData("chart-page_Slam_S7.json", "Slam_-_Novasonic_S7_ARCADE", -0.08, 0.4073, "drill")]
    [InlineData("chart-page_TribeAttacker_D10HD.json", "Tribe_Attacker_-_Hi-G_D10_HALFDOUBLE_ARCADE", 0.48, 0.5331,
        "jump")]
    [InlineData("chart-page_UglyDee_D17.json", "Ugly_Dee_-_Banya_Production_D17_ARCADE", -0.52, 0.7857,
        "twist_over90")]
    public void CruxPeakinessIsSignedAgainstThePrintedLevel(string fixture, string key,
        double peakiness, double position, string topBadge)
    {
        var page = PiuCenterDataParser.ParseChartPage(key, Fixture(fixture));

        var crux = Assert.IsType<PiuCenterCrux>(page!.Crux);
        Assert.Equal((decimal)peakiness, crux.Peakiness);
        Assert.Equal((decimal)position, crux.Position);
        Assert.Equal(topBadge, crux.Badges[0]);
    }

    [Fact]
    [Trait("Verifies", "PIUC-010")]
    public void AChartPageWithNoMetadataIsReadAsNoPage()
    {
        Assert.Null(PiuCenterDataParser.ParseChartPage("Slam_-_Novasonic_S7_ARCADE", "[[], []]"));
    }

    [Fact]
    [Trait("Verifies", "PIUC-013")]
    public void PracticeListsParseRankedEntriesPerSkillAndLevel()
    {
        var entries = PiuCenterDataParser.ParsePracticeLists(Fixture("stepchart-skills.sample.json"));

        Assert.Equal(2, entries.Select(e => e.Skill).Distinct().Count());
        var jumpS7 = entries.Where(e => e is { Skill: "jump", SordLevel: "S7" }).OrderBy(e => e.Rank).ToArray();
        Assert.Equal(20, jumpS7.Length);
        Assert.Equal(1, jumpS7[0].Rank);
        Assert.Equal("Slam_-_Novasonic_S7_ARCADE", jumpS7[0].ExternalKey);
    }

    [Fact]
    [Trait("Verifies", "PIUC-013")]
    public void DifficultyPredictionsFlattenFolderClusters()
    {
        var predictions = PiuCenterDataParser.ParseDifficultyPredictions(Fixture("tierlists.sample.json"));

        Assert.Equal(11.11m, predictions["Kill_Them!_-_Archefluxx_D10_ARCADE"]);
        Assert.True(predictions.Count > 20);
    }

    [Fact]
    [Trait("Verifies", "STEPS-003")]
    public void ChartPageStepsReadTheRawArrays()
    {
        var steps = PiuCenterDataParser.ParseChartPageSteps(Fixture("chart-page_Repentance_D20.json"));

        Assert.NotNull(steps);
        Assert.Equal(627, steps!.Taps.Count);
        Assert.Equal(577, steps.Taps.Select(t => t.Time).Distinct().Count());
        Assert.Equal(70, steps.Holds.Select(h => h.Start).Distinct().Count());
        Assert.Equal(481, steps.TickSpans.Sum(t => t.Count));
        Assert.NotNull(steps.SscFile);
        Assert.Equal("pump-double", steps.StepsType);
        Assert.Equal(20, steps.Meter);
        Assert.NotEmpty(steps.Segments);
        Assert.All(steps.Taps, t => Assert.True(t.Limb is "l" or "r"));

        Assert.Equal(8, steps.Segments.Count);
        Assert.Equal(15.65m, steps.Segments[0].Level);
        Assert.Equal(new[] { "drill", "twist_90", "mid6_doubles" }, steps.Segments[0].Badges);
        Assert.Equal(20.28m, steps.Segments.Max(s => s.Level));
        Assert.Equal(new[] { "drill", "bracket_run", "bracket_drill" }, steps.Segments[5].Badges);
    }

    [Fact]
    [Trait("Verifies", "STEPS-003")]
    public void ChartPageStepsRefuseNonJson()
    {
        Assert.Null(PiuCenterDataParser.ParseChartPageSteps("<html>the SPA shell</html>"));
    }
}

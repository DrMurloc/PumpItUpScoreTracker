using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Domain.Models;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class CensusDiffTests
{
    private static readonly string[] PhoenixBuckets =
        { "", "10", "11", "18", "25", "26", "27over", "10over", "coop" };

    private static readonly string[] Phoenix2Buckets =
        { "", "1", "9", "12", "17", "26", "27over", "10over", "coop" };

    [Theory]
    [InlineData(ChartType.Single, 18, "18")]
    [InlineData(ChartType.Double, 25, "25")]
    [InlineData(ChartType.CoOp, 18, "coop")]
    [InlineData(ChartType.Single, 28, "27over")]
    [InlineData(ChartType.Single, 5, "sub10")]
    [Trait("Verifies", "CHECK-009")]
    public void ChartsFallIntoTheBucketPhoenixWouldCountThemIn(ChartType type, int level, string expected)
    {
        Assert.Equal(expected, CensusBuckets.For(type, DifficultyLevel.From(level), PhoenixBuckets));
    }

    [Fact]
    [Trait("Verifies", "CHECK-009")]
    public void Phoenix2BucketsSubTenLevelsProperlyBecauseItsPageOffersThem()
    {
        Assert.Equal("9", CensusBuckets.For(ChartType.Single, DifficultyLevel.From(9), Phoenix2Buckets));
        Assert.Equal("sub10", CensusBuckets.For(ChartType.Single, DifficultyLevel.From(9), PhoenixBuckets));
    }

    [Fact]
    [Trait("Verifies", "CHECK-008")]
    public void AggregateBucketsAreNotPartOfThePartition()
    {
        Assert.True(CensusBuckets.IsAggregate(""));
        Assert.True(CensusBuckets.IsAggregate("10over"));
        Assert.False(CensusBuckets.IsAggregate("27over"));
        Assert.False(CensusBuckets.IsAggregate("coop"));
        Assert.DoesNotContain("10over", CensusBuckets.Partitioning(PhoenixBuckets));
        Assert.Contains("27over", CensusBuckets.Partitioning(PhoenixBuckets));
    }

    [Fact]
    [Trait("Verifies", "CHECK-009")]
    public void OurCensusCountsPassesOnlySoABreakImporterIsNotPermanentlyAhead()
    {
        var charts = Charts(("a", ChartType.Single, 18), ("b", ChartType.Single, 18), ("c", ChartType.Single, 18));
        var records = new[]
        {
            Record(charts, "a", 990000, PhoenixPlate.MarvelousGame),
            Record(charts, "b", 400000, PhoenixPlate.RoughGame, broken: true),
            new RecordedPhoenixScore(Id("c"), null, null, false, DateTimeOffset.UnixEpoch)
        };

        var census = LocalCensusBuilder.Build(MixEnum.Phoenix, records, charts, PhoenixBuckets);

        Assert.Equal(1, census.For("18").Passes);
    }

    [Fact]
    [Trait("Verifies", "CHECK-009")]
    public void OurCensusReDerivesGradesForTheMixBeingChecked()
    {
        var charts = Charts(("a", ChartType.Single, 18));
        var records = new[] { Record(charts, "a", 905000, PhoenixPlate.FairGame) };

        var phoenix = LocalCensusBuilder.Build(MixEnum.Phoenix, records, charts, PhoenixBuckets);
        var phoenix2 = LocalCensusBuilder.Build(MixEnum.Phoenix2, records, charts, PhoenixBuckets);

        Assert.NotEqual(
            phoenix.For("18").Grades.Single().Key,
            phoenix2.For("18").Grades.Single().Key);
    }

    [Fact]
    public void OurPumbilityIsTheMergedTopFiftyWithBreaksAndCoOpExcluded()
    {
        var charts = Charts(("a", ChartType.Single, 20), ("b", ChartType.Double, 20),
            ("c", ChartType.CoOp, 20), ("d", ChartType.Single, 20));
        var records = new[]
        {
            Record(charts, "a", 990000, PhoenixPlate.MarvelousGame),
            Record(charts, "b", 990000, PhoenixPlate.MarvelousGame),
            Record(charts, "c", 990000, PhoenixPlate.MarvelousGame),
            Record(charts, "d", 990000, PhoenixPlate.MarvelousGame, broken: true)
        };

        var all = LocalCensusBuilder.Pumbility(MixEnum.Phoenix, records, charts);
        var singleOnly = LocalCensusBuilder.Pumbility(MixEnum.Phoenix,
            new[] { records[0] }, charts);

        Assert.Equal(singleOnly * 2, all, 3);
    }

    [Fact]
    public void OurPumbilityIgnoresRecordsForChartsTheMixDoesNotHave()
    {
        var charts = Charts(("a", ChartType.Single, 20));
        var records = new[]
        {
            Record(charts, "a", 990000, PhoenixPlate.MarvelousGame),
            new RecordedPhoenixScore(Id("ff"), PhoenixScore.From(999000), PhoenixPlate.PerfectGame, false,
                DateTimeOffset.UnixEpoch)
        };

        Assert.Equal(LocalCensusBuilder.Pumbility(MixEnum.Phoenix, new[] { records[0] }, charts),
            LocalCensusBuilder.Pumbility(MixEnum.Phoenix, records, charts), 3);
    }

    [Fact]
    [Trait("Verifies", "CHECK-010")]
    public void ABucketPiuGameHasMorePassesInReadsAsMissingScores()
    {
        var official = Census(("18", 366), ("21", 227));
        var local = Census(("18", 365), ("21", 225));

        var findings = CensusDiff.Compare(official, local);

        Assert.Equal(2, findings.Count);
        Assert.Equal(new[] { ("18", 1), ("21", 2) },
            findings.Select(f => (f.Bucket, f.Count)).ToArray());
        Assert.All(findings, f => Assert.Equal(CensusFindingKind.Missing, f.Kind));
    }

    [Fact]
    [Trait("Verifies", "CHECK-010")]
    public void HoldingMoreThanPiuGameIsReportedButIsNotAnError()
    {
        var findings = CensusDiff.Compare(Census(("18", 10)), Census(("18", 12)));

        var finding = Assert.Single(findings);
        Assert.Equal(CensusFindingKind.Extra, finding.Kind);
        Assert.Equal(2, finding.Count);
        Assert.Empty(CensusDiff.BucketsToRepair(findings));
    }

    [Fact]
    [Trait("Verifies", "CHECK-010")]
    public void MatchingTotalsAcrossDifferentBucketsIsStillAFinding()
    {
        var official = Census(("18", 366), ("sub10", 75));
        var local = Census(("18", 365), ("sub10", 76));

        Assert.Equal(official.TotalPasses, local.TotalPasses);
        var findings = CensusDiff.Compare(official, local);

        Assert.Equal(CensusFindingKind.Missing, findings.Single(f => f.Bucket == "18").Kind);
        Assert.Equal(CensusFindingKind.Extra, findings.Single(f => f.Bucket == "sub10").Kind);
    }

    [Fact]
    [Trait("Verifies", "CHECK-010")]
    public void AShiftedGradeSpreadAtMatchingTotalsReadsAsOutOfDateScores()
    {
        var official = Census(("18", 3, Grades(("AA", 2), ("A_PLUS", 1))));
        var local = Census(("18", 3, Grades(("AA", 1), ("A_PLUS", 2))));

        var finding = Assert.Single(CensusDiff.Compare(official, local));

        Assert.Equal(CensusFindingKind.OutOfDate, finding.Kind);
        Assert.Equal("AA", finding.Band);
        Assert.True(finding.IsGradeBand);
        Assert.Equal(1, finding.Count);
    }

    [Fact]
    [Trait("Verifies", "CHECK-010")]
    public void PhoenixFallsBackToPlateBandsBecauseItPublishesNoGrades()
    {
        var official = Census(("18", 2, Grades(), Plates(("mg", 2))));
        var local = Census(("18", 2, Grades(), Plates(("mg", 1), ("tg", 1))));

        var finding = Assert.Single(CensusDiff.Compare(official, local));

        Assert.Equal("mg", finding.Band);
        Assert.False(finding.IsGradeBand);
    }

    [Fact]
    [Trait("Verifies", "CHECK-010")]
    public void AShortBucketDoesNotAlsoReportItsBandsAsOutOfDate()
    {
        var official = Census(("18", 3, Grades(("AA", 3))));
        var local = Census(("18", 1, Grades(("AA", 1))));

        var finding = Assert.Single(CensusDiff.Compare(official, local));

        Assert.Equal(CensusFindingKind.Missing, finding.Kind);
        Assert.Null(finding.Band);
    }

    [Fact]
    [Trait("Verifies", "CHECK-010")]
    public void AnAgreeingCensusFindsNothing()
    {
        var census = Census(("18", 366, Grades(("AA", 366))));

        Assert.Empty(CensusDiff.Compare(census, census));
        Assert.Empty(CensusDiff.BucketsToRepair(CensusDiff.Compare(census, census)));
    }

    [Fact]
    [Trait("Verifies", "CHECK-010")]
    [Trait("Verifies", "CHECK-011")]
    public void OnlyTheBucketsThatCouldGainSomethingAreReRead()
    {
        var findings = new[]
        {
            new CensusFinding("18", CensusFindingKind.Missing, 1),
            new CensusFinding("21", CensusFindingKind.OutOfDate, 1, "AA", true),
            new CensusFinding("24", CensusFindingKind.Extra, 3)
        };

        Assert.Equal(new[] { "18", "21" }, CensusDiff.BucketsToRepair(findings));
    }

    [Fact]
    [Trait("Verifies", "CHECK-011")]
    public void ABucketWithTwoFindingsIsOnlyReadOnce()
    {
        var findings = new[]
        {
            new CensusFinding("18", CensusFindingKind.OutOfDate, 1, "AA", true),
            new CensusFinding("18", CensusFindingKind.OutOfDate, 2, "SS", true)
        };

        Assert.Equal(new[] { "18" }, CensusDiff.BucketsToRepair(findings));
    }

    [Fact]
    [Trait("Verifies", "CHECK-011")]
    public void TheSubTenResidualIsNotRepairable()
    {
        var findings = new[] { new CensusFinding("sub10", CensusFindingKind.Missing, 1) };

        Assert.Empty(CensusDiff.BucketsToRepair(findings));
    }

    private static Guid Id(string key)
    {
        return new Guid(key.PadRight(32, '0'));
    }

    private static Dictionary<Guid, Chart> Charts(params (string Key, ChartType Type, int Level)[] charts)
    {
        return charts.ToDictionary(c => Id(c.Key),
            c => new ChartBuilder().WithId(Id(c.Key)).WithType(c.Type).WithLevel(c.Level).Build());
    }

    private static RecordedPhoenixScore Record(IReadOnlyDictionary<Guid, Chart> charts, string key, int score,
        PhoenixPlate plate, bool broken = false)
    {
        return new RecordedPhoenixScore(Id(key), PhoenixScore.From(score), plate, broken, DateTimeOffset.UnixEpoch);
    }

    private static Dictionary<string, int> Grades(params (string Band, int Count)[] bands)
    {
        return bands.ToDictionary(b => b.Band, b => b.Count, StringComparer.Ordinal);
    }

    private static Dictionary<string, int> Plates(params (string Band, int Count)[] bands)
    {
        return bands.ToDictionary(b => b.Band, b => b.Count, StringComparer.Ordinal);
    }

    private static AccountCensus Census(params (string Bucket, int Passes)[] buckets)
    {
        return new AccountCensus(MixEnum.Phoenix,
            buckets.ToDictionary(b => b.Bucket,
                b => new CensusBucket(b.Bucket, b.Passes, Grades(), Plates()), StringComparer.Ordinal), 0);
    }

    private static AccountCensus Census(params (string Bucket, int Passes, Dictionary<string, int> Grades)[] buckets)
    {
        return new AccountCensus(MixEnum.Phoenix,
            buckets.ToDictionary(b => b.Bucket,
                b => new CensusBucket(b.Bucket, b.Passes, b.Grades, Plates()), StringComparer.Ordinal), 0);
    }

    private static AccountCensus Census(
        params (string Bucket, int Passes, Dictionary<string, int> Grades, Dictionary<string, int> Plates)[] buckets)
    {
        return new AccountCensus(MixEnum.Phoenix,
            buckets.ToDictionary(b => b.Bucket,
                b => new CensusBucket(b.Bucket, b.Passes, b.Grades, b.Plates), StringComparer.Ordinal), 0);
    }
}

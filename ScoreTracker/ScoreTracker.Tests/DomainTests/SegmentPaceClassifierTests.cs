using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public class SegmentPaceClassifierTests
{
    private static EnrichedStepChart Chart(int? meter, string? stepsType, params decimal[] ratesPerSecond)
    {
        var rows = new List<EnrichedRow>();
        var segments = new List<SnapshotSegment>();
        decimal start = 0;
        foreach (var rate in ratesPerSecond)
        {
            var end = start + 10;
            if (rate > 0)
                for (var t = start; t < end; t += 1 / rate)
                    rows.Add(new EnrichedRow(t));
            segments.Add(new SnapshotSegment(start, end, null));
            start = end;
        }

        return new EnrichedStepChart(5, false, rows, Array.Empty<SnapshotHold>(),
            Array.Empty<decimal>(), segments, Array.Empty<SnapshotRange>(),
            new Dictionary<MixEnum, StepChartVerdict>(), rows.Count, 0,
            StepsType: stepsType, Meter: meter);
    }

    private static Dictionary<Guid, EnrichedStepChart> Stamp(Dictionary<Guid, EnrichedStepChart> charts)
    {
        var paces = SegmentPaceClassifier.Paces(charts.ToDictionary(chart => chart.Key, chart => SegmentPaceClassifier.Bursts(chart.Value)));
        return charts.ToDictionary(chart => chart.Key, chart => chart.Value with { Segments = chart.Value.Segments.Select((segment, at) => segment with { Pace = paces[chart.Key][at] }).ToArray() });
    }

    [Fact]
    [Trait("Verifies", "STEPS-005")]
    public void StampsPaceByBurstRateAgainstTheFoldersOwnDistribution()
    {
        var charts = new Dictionary<Guid, EnrichedStepChart>
        {
            [Guid.NewGuid()] = Chart(20, "pump-single", 1, 2, 4, 5, 8, 10),
            [Guid.NewGuid()] = Chart(20, "pump-single", 16, 20, 25, 32, 40, 50)
        };

        var stamped = Stamp(charts);
        var slowChart = stamped.Values.Single(c => c.Rows.Count < 400);
        var fastChart = stamped.Values.Single(c => c.Rows.Count >= 400);

        Assert.Equal(SegmentPaceClassifier.VerySlow, slowChart.Segments[0].Pace);
        Assert.Equal(SegmentPaceClassifier.Slow, slowChart.Segments[1].Pace);
        Assert.Null(slowChart.Segments[2].Pace);
        Assert.Null(fastChart.Segments[2].Pace);
        Assert.Equal(SegmentPaceClassifier.Fast, fastChart.Segments[3].Pace);
        Assert.Equal(SegmentPaceClassifier.Fast, fastChart.Segments[4].Pace);
        Assert.Equal(SegmentPaceClassifier.VeryFast, fastChart.Segments[5].Pace);
    }

    [Fact]
    [Trait("Verifies", "STEPS-005")]
    public void AShortBurstOutranksALongUnbrokenRun()
    {
        var marathon = Chart(21, "pump-single",
            10.7m, 10.7m, 10.7m, 10.7m, 10.7m, 10.7m, 10.7m, 10.7m, 10.7m, 10.7m, 10.7m);

        var burstRows = Enumerable.Range(0, 8).Select(i => new EnrichedRow(100 + i * 0.0625m)).ToList();
        var burstChart = new EnrichedStepChart(5, false, burstRows, Array.Empty<SnapshotHold>(),
            Array.Empty<decimal>(), new[] { new SnapshotSegment(100, 110, null) },
            Array.Empty<SnapshotRange>(), new Dictionary<MixEnum, StepChartVerdict>(), 8, 0,
            StepsType: "pump-single", Meter: 21);

        var stamped = Stamp(new Dictionary<Guid, EnrichedStepChart>
        {
            [Guid.NewGuid()] = marathon,
            [Guid.NewGuid()] = burstChart
        });

        var drills = stamped.Values.Single(c => c.Segments.Count == 1);
        var runs = stamped.Values.Single(c => c.Segments.Count > 1);
        Assert.Equal(SegmentPaceClassifier.VeryFast, drills.Segments[0].Pace);
        Assert.All(runs.Segments, s => Assert.NotEqual(SegmentPaceClassifier.VeryFast, s.Pace));
    }

    [Fact]
    [Trait("Verifies", "STEPS-005")]
    public void FoldersJudgeIndependently()
    {
        var slowFolder = Guid.NewGuid();
        var fastFolder = Guid.NewGuid();
        var charts = new Dictionary<Guid, EnrichedStepChart>
        {
            [slowFolder] = Chart(10, "pump-single", 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 7, 8),
            [fastFolder] = Chart(24, "pump-single", 8, 9, 10, 10, 11, 11, 12, 12, 13, 13, 14, 15)
        };

        var stamped = Stamp(charts);

        Assert.Equal(SegmentPaceClassifier.VeryFast, stamped[slowFolder].Segments[^1].Pace);
        Assert.Equal(SegmentPaceClassifier.VerySlow, stamped[fastFolder].Segments[0].Pace);
    }

    [Fact]
    [Trait("Verifies", "STEPS-005")]
    public void ATinyFolderStampsNothing()
    {
        var charts = new Dictionary<Guid, EnrichedStepChart>
        {
            [Guid.NewGuid()] = Chart(26, "pump-double", 3, 9, 12)
        };

        var stamped = Stamp(charts);

        Assert.All(stamped.Values.Single().Segments, s => Assert.Null(s.Pace));
    }

    [Fact]
    [Trait("Verifies", "STEPS-005")]
    public void ChartsWithoutAFolderPassThroughUntouched()
    {
        var charts = new Dictionary<Guid, EnrichedStepChart>
        {
            [Guid.NewGuid()] = Chart(null, null, 5, 6, 7)
        };

        var stamped = Stamp(charts);

        Assert.All(stamped.Values.Single().Segments, s => Assert.Null(s.Pace));
    }

    [Fact]
    [Trait("Verifies", "STEPS-005")]
    public void BurstMeasuresWindowsAndSparseSpansHonestly()
    {
        var burst8 = Enumerable.Range(0, 8).Select(i => i * 0.0625m).ToArray();
        Assert.Equal(16m, SegmentPaceClassifier.Burst(burst8, 0, 10));

        Assert.Equal(1m, SegmentPaceClassifier.Burst(new[] { 0m, 1m, 2m }, 0, 10));
        Assert.Null(SegmentPaceClassifier.Burst(new[] { 5m }, 0, 10));
        Assert.Null(SegmentPaceClassifier.Burst(Array.Empty<decimal>(), 0, 10));

        Assert.Null(SegmentPaceClassifier.Burst(new[] { 20m, 21m }, 0, 10));
    }
}

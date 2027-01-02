using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ScoreTracker.Catalog.Domain;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class ChartBadgeProfileTests
{
    private static readonly IReadOnlyDictionary<string, string> NotReadByTheEngine =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [PiuCenterMetrics.Source] = "the source's name, not a measurement",
            [PiuCenterMetrics.DataVersion] = "provenance — which release banked the row",
            [PiuCenterMetrics.HoldRows] = "the score calculator's hold-tick decomposition",
            [PiuCenterMetrics.HoldShare] = "never banked — WithNoteCount derives and writes it",
            [PiuCenterMetrics.DifficultyPrediction] = "their level guess; the tier lists own ours",
            [PiuCenterMetrics.CruxLevel] = "peakiness is this against the printed level",
            [PiuCenterMetrics.CruxPosition] = "where the crux sits, which no chip says",
            [PiuCenterMetrics.CruxEnps] = "the crux's speed, which no chip says",
            [PiuCenterMetrics.LastSegmentIsPeak] = "the recap's ending-strength read",
            [PiuCenterMetrics.PackIsPhoenix] = "which mix's simfile was analyzed — provenance"
        };

    private static readonly IReadOnlySet<string> ReadOntoTheirOwnProperty =
        new HashSet<string>(StringComparer.Ordinal)
            { PiuCenterMetrics.CruxPeakiness, PiuCenterMetrics.CruxDuration };

    [Fact]
    public void EveryBankedScalarEitherReachesTheEngineOrSaysWhyItDoesNot()
    {
        var chartId = Guid.NewGuid();
        var scalars = typeof(PiuCenterMetrics)
            .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.NonPublic)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!)
            .Where(name => !name.EndsWith(":", StringComparison.Ordinal))
            .ToArray();

        var profile = ChartBadgeProfile.From(chartId,
            scalars.Select(name => new ChartSkillMetric(chartId, name, 1m, null)));

        var dropped = scalars
            .Where(name => !NotReadByTheEngine.ContainsKey(name))
            .Where(name => !ReadOntoTheirOwnProperty.Contains(name))
            .Where(name => profile.GeometryOf(name) == null)
            .ToArray();

        Assert.True(dropped.Length == 0,
            "These metrics are banked but never reach the chip rules, so a claim reading one " +
            "cannot fire and cannot say why: " + string.Join(", ", dropped));
        Assert.Equal(1m, profile.CruxPeakiness);
        Assert.Equal(1m, profile.CruxDuration);
    }

    [Fact]
    [Trait("Verifies", "SKILLS-008")]
    public void SpeedAndTheLongestRunReadTheMetricsTheyAreMeasuredFrom()
    {
        var chartId = Guid.NewGuid();
        var profile = ChartBadgeProfile.From(chartId, new[]
        {
            new ChartSkillMetric(chartId, PiuCenterMetrics.Nps, 9.5m, null),
            new ChartSkillMetric(chartId, PiuCenterMetrics.ChartSpan, 120m, null),
            new ChartSkillMetric(chartId, PiuCenterMetrics.SustainTime, 40m, null)
        });

        Assert.Equal(9.5m, profile.GeometryOf(PiuCenterMetrics.Nps));
        Assert.Equal(120m, profile.GeometryOf(PiuCenterMetrics.ChartSpan));
        Assert.Equal(40m, profile.GeometryOf(PiuCenterMetrics.SustainTime));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-009")]
    public void TheNoteCountDerivesTheHoldShareFromTheBankedStepCount()
    {
        var chartId = Guid.NewGuid();
        var profile = ChartBadgeProfile.From(chartId, new[]
        {
            new ChartSkillMetric(chartId, PiuCenterMetrics.TapRows, 156m, null),
            new ChartSkillMetric(chartId, PiuCenterMetrics.HoldTicks, 848m, null)
        }).WithNoteCount(1000);

        Assert.Equal(0.844m, profile.GeometryOf(PiuCenterMetrics.HoldShare));
        Assert.True(profile.HoldsAreCredible);
    }

    [Fact]
    [Trait("Verifies", "SKILLS-009")]
    public void AFileThatCannotAccountForTheInferredHoldsIsNotBelieved()
    {
        var chartId = Guid.NewGuid();
        var profile = ChartBadgeProfile.From(chartId, new[]
        {
            new ChartSkillMetric(chartId, PiuCenterMetrics.TapRows, 278m, null),
            new ChartSkillMetric(chartId, PiuCenterMetrics.HoldTicks, 123m, null)
        }).WithNoteCount(803);

        Assert.False(profile.HoldsAreCredible);
        Assert.NotNull(profile.GeometryOf(PiuCenterMetrics.HoldShare));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-009")]
    public void AnImpossibleOrAbsentNoteCountSaysNothingAboutHolds()
    {
        var chartId = Guid.NewGuid();
        var profile = ChartBadgeProfile.From(chartId, new[]
        {
            new ChartSkillMetric(chartId, PiuCenterMetrics.TapRows, 210m, null),
            new ChartSkillMetric(chartId, PiuCenterMetrics.HoldTicks, 0m, null)
        });

        var impossible = profile.WithNoteCount(208);
        Assert.Null(impossible.GeometryOf(PiuCenterMetrics.HoldShare));
        Assert.True(impossible.HoldsAreCredible);

        Assert.Same(profile, profile.WithNoteCount(null));
    }
}

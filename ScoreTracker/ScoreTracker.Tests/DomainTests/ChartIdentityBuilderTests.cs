using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class ChartIdentityBuilderTests
{
    private sealed class Folder
    {
        private readonly List<ChartBadgeProfile> _charts = new();

        public Folder AddCharts(int count, params (string Badge, decimal Coverage)[] coverage)
        {
            for (var i = 0; i < count; i++) _charts.Add(Profile(coverage));
            return this;
        }

        public Folder AddCharts(int count, IReadOnlyDictionary<string, decimal> geometry,
            params (string Badge, decimal Coverage)[] coverage)
        {
            for (var i = 0; i < count; i++)
            {
                var spread = (decimal)i / (count * 5);
                _charts.Add(Profile(coverage, geometry: geometry.ToDictionary(
                    kv => kv.Key, kv => kv.Value + spread * kv.Value, StringComparer.OrdinalIgnoreCase)));
            }

            return this;
        }

        public static ChartBadgeProfile Profile((string Badge, decimal Coverage)[] coverage,
            IReadOnlyDictionary<string, int>? dominance = null, decimal? peakiness = null,
            IReadOnlyList<string>? cruxBadges = null, decimal? cruxDuration = null,
            IReadOnlyDictionary<string, decimal>? geometry = null)
        {
            return new ChartBadgeProfile(Guid.NewGuid(),
                coverage.ToDictionary(c => c.Badge, c => c.Coverage, StringComparer.OrdinalIgnoreCase),
                dominance ?? new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase),
                peakiness, cruxBadges ?? Array.Empty<string>(), cruxDuration, geometry);
        }

        public decimal SpeedBound(IReadOnlyDictionary<string, decimal> probe, bool fast)
        {
            var subject = Profile(Array.Empty<(string, decimal)>(), geometry: probe);
            var baseline = FolderBaselineBuilder.Build(MixEnum.Phoenix, ChartType.Double, 24,
                    _charts.Append(subject).ToArray())
                .Single(b => b.Badge == PiuCenterMetrics.Nps);
            return fast ? baseline.DrenchedCutoff : baseline.CoreCutoff;
        }

        public IReadOnlyList<IdentityChipRecord> ChipsFor(ChartBadgeProfile subject)
        {
            var all = _charts.Append(subject).ToArray();
            var baselines = FolderBaselineBuilder.Build(MixEnum.Phoenix, ChartType.Double, 24, all)
                .ToDictionary(b => b.Badge, b => b, StringComparer.OrdinalIgnoreCase);
            return ChartIdentityBuilder.Build(subject, baselines);
        }
    }

    private static IEnumerable<string> Badges(IReadOnlyList<IdentityChipRecord> chips, IdentityChipKind kind)
    {
        return chips.Where(c => c.Kind == kind).Select(c => c.Badge);
    }

    private static IEnumerable<string> IdentityBadges(IReadOnlyList<IdentityChipRecord> chips)
    {
        return chips.Where(c => c.Tier == IdentityTier.Identity).Select(c => c.Badge);
    }

    private static IReadOnlyDictionary<string, decimal> Geometry(decimal mid6 = 0.92m, decimal sideOn = 0.22m,
        decimal crossed = 0.05m, decimal brackets = 0.06m, decimal mid4 = 0.70m, decimal tension = 30m,
        decimal repeated = 0.20m, decimal longestRun = 0m, decimal span = 100m)
    {
        return new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
        {
            [PiuCenterMetrics.PadShareMid6] = mid6,
            [PiuCenterMetrics.PadShareMid4] = mid4,
            [PiuCenterMetrics.StanceSideOn] = sideOn,
            [PiuCenterMetrics.StanceCrossed] = crossed,
            [PiuCenterMetrics.BracketRowShare] = brackets,
            [PiuCenterMetrics.TimeUnderTension] = tension,
            [PiuCenterMetrics.RepeatedPanelShare] = repeated,
            [PiuCenterMetrics.SustainTime] = longestRun,
            [PiuCenterMetrics.ChartSpan] = span
        };
    }

    [Fact]
    [Trait("Verifies", "SKILLS-019")]
    public void ALimbPredictedBadgeNeedsTheNotePatternItIsMadeOf()
    {
        var folder = new Folder().AddCharts(20, Geometry(), ("run", 0.5m));
        var picks = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["footswitch"] = 1 };
        var headless = Folder.Profile(new[] { ("footswitch", 0.4545m) }, picks,
            geometry: Geometry(repeated: 0.158m));
        var phantom = Folder.Profile(new[] { ("footswitch", 0.4545m) }, picks,
            geometry: Geometry(repeated: 0.017m));

        Assert.Contains("footswitch", IdentityBadges(folder.ChipsFor(headless)));
        Assert.DoesNotContain("footswitch", IdentityBadges(folder.ChipsFor(phantom)));
        Assert.DoesNotContain(folder.ChipsFor(phantom), c => c.Badge == "footswitch");
    }

    [Theory]
    [InlineData(46.5, true)]
    [InlineData(22.5, true)]
    [InlineData(14.3, false)]
    [InlineData(11.2, false)]
    [Trait("Verifies", "SKILLS-010")]
    public void TheLongestRunIsAClaimWhenItIsMostOfTheChart(double sharePercent, bool expected)
    {
        var folder = new Folder().AddCharts(20, Geometry(), ("run", 0.5m));
        var chart = Folder.Profile(Array.Empty<(string, decimal)>(),
            geometry: Geometry(longestRun: (decimal)sharePercent, span: 100m));

        var chips = folder.ChipsFor(chart);
        var run = chips.SingleOrDefault(c => c.Kind == IdentityChipKind.LongestRun);

        Assert.Equal(expected, run != null);
        if (expected) Assert.Equal((decimal)sharePercent, run!.Detail);
    }

    [Fact]
    [Trait("Verifies", "SKILLS-005")]
    [Trait("Verifies", "SKILLS-016")]
    public void ADominanceOnlyPickIsCarriedAsTheirOpinionButNeverAsOurMeasurement()
    {
        var folder = new Folder().AddCharts(20, Geometry(), ("bracket", 0.45m), ("mid6_doubles", 0.5m));
        var picks = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            { ["anchor_run"] = 1, ["drill"] = 2, ["bracket_drill"] = 3 };
        var achluoias = Folder.Profile(
            new[] { ("anchor_run", 0.375m), ("drill", 0.375m), ("bracket", 0.125m) },
            picks, geometry: Geometry());
        var barelyBrackets = Folder.Profile(
            new[] { ("anchor_run", 0.375m), ("drill", 0.375m), ("bracket", 0.125m) },
            picks, geometry: Geometry(brackets: 0.004m));

        var chips = folder.ChipsFor(achluoias);

        Assert.DoesNotContain(chips, c => c.Badge == "bracket");
        Assert.Contains("anchor_run", Badges(chips, IdentityChipKind.Unique));
        Assert.Contains("bracket_drill", IdentityBadges(chips));
        Assert.DoesNotContain("bracket_drill", IdentityBadges(folder.ChipsFor(barelyBrackets)));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-012")]
    public void TheChartWithTheMostOfABadgeInItsFolderClaimsIt()
    {
        var folder = new Folder()
            .AddCharts(14, ("doublestep", 0.30m))
            .AddCharts(5, ("doublestep", 0.50m));
        var nakaka = Folder.Profile(new[] { ("doublestep", 0.7143m) });

        var chips = folder.ChipsFor(nakaka);

        Assert.Contains("doublestep", IdentityBadges(chips));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-012")]
    public void ACommonTechniqueTakesMoreThanAFewSegmentsToClaim()
    {
        var folder = new Folder()
            .AddCharts(1, ("jack", 0.50m)).AddCharts(1, ("jack", 0.48m))
            .AddCharts(1, ("jack", 0.46m)).AddCharts(1, ("jack", 0.44m))
            .AddCharts(9, ("jack", 0.15m))
            .AddCharts(8, ("mid6_doubles", 0.5m));
        var thatKitty = Folder.Profile(new[] { ("jack", 0.4286m) });

        var chips = folder.ChipsFor(thatKitty);

        Assert.DoesNotContain("jack", IdentityBadges(chips));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-019")]
    public void BracketBadgesAreVetoedOnAChartThatBarelyBrackets()
    {
        var folder = new Folder().AddCharts(20, Geometry(), ("run", 0.5m));
        var heliosphere = Folder.Profile(new[] { ("bracket_jump", 0.45m), ("drill", 0.4444m) },
            peakiness: 1.02m, cruxBadges: new[] { "run", "bracket_jump", "drill" }, cruxDuration: 14.4m,
            geometry: Geometry(brackets: 0.013m));

        var chips = folder.ChipsFor(heliosphere);

        Assert.DoesNotContain(chips, c => c.Badge == "bracket_jump");
        var section = Assert.Single(chips.Where(c => c.Kind == IdentityChipKind.HardSection));
        Assert.DoesNotContain(section.Badges!, b => b.Badge == "bracket_jump");
        Assert.Contains("drill", IdentityBadges(chips));
        Assert.Equal(new[] { "run" }, section.Badges!.Select(b => b.Badge));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-015")]
    public void TheHardestStretchIsOneChipCarryingItsLengthAndItsBadges()
    {
        var folder = new Folder().AddCharts(20, Geometry(), ("run", 0.5m));
        var bsPower = Folder.Profile(Array.Empty<(string, decimal)>(),
            peakiness: 0.62m, cruxBadges: new[] { "drill", "twist_90", "mid4_doubles" }, cruxDuration: 9.75m,
            geometry: Geometry());

        var chips = folder.ChipsFor(bsPower);

        var section = Assert.Single(chips.Where(c => c.Kind == IdentityChipKind.HardSection));
        Assert.Equal(9.75m, section.Detail);
        Assert.Equal(new[] { "drill", "twist_90" }, section.Badges!.Select(b => b.Badge));
        Assert.Equal(IdentityTier.Identity, section.Tier);
    }

    [Theory]
    [InlineData(0.17, false, null)]
    [InlineData(0.29, false, IdentityTier.Feature)]
    [InlineData(0.62, false, IdentityTier.Identity)]
    [InlineData(0.80, true, IdentityTier.Identity)]
    [Trait("Verifies", "SKILLS-014")]
    [Trait("Verifies", "SKILLS-015")]
    public void AHardStretchIsNamedLongBeforeItIsCalledASpike(double peakiness, bool expectSpike,
        IdentityTier? expectedTier)
    {
        var folder = new Folder().AddCharts(20, Geometry(), ("run", 0.5m));
        var chart = Folder.Profile(Array.Empty<(string, decimal)>(),
            peakiness: (decimal)peakiness, cruxBadges: new[] { "run" }, cruxDuration: 15m,
            geometry: Geometry());

        var chips = folder.ChipsFor(chart);

        Assert.Equal(expectSpike, chips.Any(c => c.Kind == IdentityChipKind.Spike));
        var section = chips.SingleOrDefault(c => c.Kind == IdentityChipKind.HardSection);
        Assert.Equal(expectedTier, section?.Tier);
    }

    [Theory]
    [InlineData(1.0, true)]
    [InlineData(0.9948, false)]
    [Trait("Verifies", "SKILLS-006")]
    public void HalfDoubleMeansTheChartNeverLeavesTheMiddleSix(double mid6, bool expected)
    {
        var folder = new Folder().AddCharts(20, Geometry(), ("run", 0.5m));
        var chart = Folder.Profile(Array.Empty<(string, decimal)>(),
            geometry: Geometry(mid6: (decimal)mid6, mid4: 0.79m));

        var chips = folder.ChipsFor(chart);

        Assert.Equal(expected, chips.Any(c => c.Badge == IdentityClaimKeys.HalfDouble));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-007")]
    public void AChartThatCrossesHardIsNotTwistlessNoMatterHowRarelyItTurns()
    {
        var folder = new Folder().AddCharts(20, Geometry(), ("run", 0.5m));
        var vook = Folder.Profile(Array.Empty<(string, decimal)>(),
            geometry: Geometry(sideOn: 0.088m, crossed: 0.078m));
        var jupin = Folder.Profile(Array.Empty<(string, decimal)>(),
            geometry: Geometry(sideOn: 0.0m, crossed: 0.0m));

        Assert.DoesNotContain(IdentityClaimKeys.Twistless, folder.ChipsFor(vook).Select(c => c.Badge));
        Assert.Contains(IdentityClaimKeys.Twistless, folder.ChipsFor(jupin).Select(c => c.Badge));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-008")]
    public void SpeedOnlyClaimsAChartAtTheExtremes()
    {
        var folder = new Folder();
        for (var i = 0; i < 20; i++) folder.AddCharts(1, Speeds(9.5m + i * 0.1m), ("run", 0.5m));

        var fastBound = folder.SpeedBound(Speeds(11m), true);
        Assert.Equal(IdentityClaimKeys.VeryFast, SpeedClaim(folder, fastBound + 0.2m));
        Assert.Null(SpeedClaim(folder, fastBound - 0.2m));

        var slowBound = folder.SpeedBound(Speeds(11m), false);
        Assert.Equal(IdentityClaimKeys.VerySlow, SpeedClaim(folder, slowBound - 0.2m));
        Assert.Null(SpeedClaim(folder, slowBound + 0.2m));
    }

    private static string? SpeedClaim(Folder folder, decimal nps)
    {
        var chart = Folder.Profile(Array.Empty<(string, decimal)>(), geometry: Speeds(nps));
        return folder.ChipsFor(chart).FirstOrDefault(c => c.Kind == IdentityChipKind.Speed)?.Badge;
    }

    private static IReadOnlyDictionary<string, decimal> Speeds(decimal nps)
    {
        var geometry = Geometry().ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase);
        geometry[PiuCenterMetrics.Nps] = nps;
        return geometry;
    }

    [Fact]
    [Trait("Verifies", "SKILLS-013")]
    public void SustainedNeedsTheFolderToAgreeTheChartIsLong()
    {
        var folder = new Folder().AddCharts(20, Geometry(tension: 30m), ("run", 0.5m));
        var pick = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["sustained"] = 1 };
        var monolith = Folder.Profile(Array.Empty<(string, decimal)>(), pick, geometry: Geometry(tension: 10m));
        var gargoyle = Folder.Profile(Array.Empty<(string, decimal)>(), pick, geometry: Geometry(tension: 141m));

        Assert.DoesNotContain("sustained", IdentityBadges(folder.ChipsFor(monolith)));
        Assert.Contains("sustained", IdentityBadges(folder.ChipsFor(gargoyle)));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-009")]
    public void HoldShareClaimsAChartOnlyAtTheOuterDeciles()
    {
        var folder = new Folder();
        for (var i = 0; i < 20; i++) folder.AddCharts(1, Holds(0.30m + i * 0.01m), ("run", 0.5m));

        Assert.Equal(IdentityClaimKeys.HoldHeavy, HoldClaim(folder, 0.70m));
        Assert.Equal(IdentityClaimKeys.FewHolds, HoldClaim(folder, 0.10m));
        Assert.Null(HoldClaim(folder, 0.40m));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-009")]
    public void FewHoldsSaysNothingWhereHoldsAreNotTheNorm()
    {
        var folder = new Folder();
        for (var i = 0; i < 18; i++) folder.AddCharts(1, Holds(0m), ("run", 0.5m));
        folder.AddCharts(1, Holds(0.40m), ("run", 0.5m));
        folder.AddCharts(1, Holds(0.45m), ("run", 0.5m));

        Assert.Null(HoldClaim(folder, 0m));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-009")]
    public void HoldClaimsNeedFifteenMeasuredPeers()
    {
        var thin = new Folder();
        for (var i = 0; i < 13; i++) thin.AddCharts(1, Holds(0.30m + i * 0.01m), ("run", 0.5m));
        Assert.Null(HoldClaim(thin, 0.70m));
        Assert.Null(HoldClaim(thin, 0.10m));

        var enough = new Folder();
        for (var i = 0; i < 14; i++) enough.AddCharts(1, Holds(0.30m + i * 0.01m), ("run", 0.5m));
        Assert.Equal(IdentityClaimKeys.HoldHeavy, HoldClaim(enough, 0.70m));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-009")]
    public void AHighHoldClaimNeedsAFileThatCanAccountForIt()
    {
        var folder = new Folder();
        for (var i = 0; i < 20; i++) folder.AddCharts(1, Holds(0.30m + i * 0.01m), ("run", 0.5m));
        var destination = Folder.Profile(Array.Empty<(string, decimal)>(), geometry: Holds(0.65m))
            with { HoldsAreCredible = false };

        Assert.DoesNotContain(folder.ChipsFor(destination), c => c.Kind == IdentityChipKind.Holds);
    }

    private static string? HoldClaim(Folder folder, decimal share)
    {
        var chart = Folder.Profile(Array.Empty<(string, decimal)>(), geometry: Holds(share));
        return folder.ChipsFor(chart).FirstOrDefault(c => c.Kind == IdentityChipKind.Holds)?.Badge;
    }

    private static IReadOnlyDictionary<string, decimal> Holds(decimal share)
    {
        var geometry = Geometry().ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase);
        geometry[PiuCenterMetrics.HoldShare] = share;
        return geometry;
    }

    [Fact]
    [Trait("Verifies", "SKILLS-009")]
    public void ThatKittyClaimsHoldHeavyOnceTheNoteCountArrives()
    {
        var folder = new Folder();
        for (var i = 0; i < 20; i++)
        {
            var geometry = Geometry(mid6: 0.87m, sideOn: 0.28m + i * 0.003m)
                .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase);
            geometry[PiuCenterMetrics.HoldShare] = 0.35m + i * 0.013m;
            folder.AddCharts(1, geometry, ("mid6_doubles", 0.5m), ("jack", 0.45m));
        }

        var kittyGeometry = Geometry(mid6: 0.958m, sideOn: 0.286m)
            .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase);
        kittyGeometry[PiuCenterMetrics.TapRows] = 354m;
        kittyGeometry[PiuCenterMetrics.HoldTicks] = 740m;
        var thatKitty = Folder.Profile(new[] { ("jack", 0.4286m) },
                peakiness: 0.17m, geometry: kittyGeometry)
            .WithNoteCount(1087);

        var chips = folder.ChipsFor(thatKitty);

        Assert.Equal(new[] { IdentityClaimKeys.HoldHeavy }, IdentityBadges(chips).ToArray());
    }

    [Fact]
    [Trait("Verifies", "SKILLS-003")]
    public void AChartThatEarnsNothingClaimsNothing()
    {
        var folder = new Folder().AddCharts(20, Geometry(mid6: 0.87m, sideOn: 0.28m),
            ("mid6_doubles", 0.5m), ("jack", 0.45m));
        var thatKitty = Folder.Profile(new[] { ("jack", 0.4286m) },
            peakiness: 0.17m, geometry: Geometry(mid6: 0.958m, sideOn: 0.286m));

        var chips = folder.ChipsFor(thatKitty);

        Assert.Empty(chips.Where(c => c.Tier == IdentityTier.Identity));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-003")]
    public void GeometryClaimsStackWhenAChartEarnsBoth()
    {
        var folder = new Folder().AddCharts(20, Geometry(sideOn: 0.20m), ("run", 0.5m));
        var duel = Folder.Profile(Array.Empty<(string, decimal)>(),
            geometry: Geometry(mid6: 1.0m, sideOn: 0.539m, crossed: 0.305m));

        var badges = folder.ChipsFor(duel).Select(c => c.Badge).ToArray();

        Assert.Contains(IdentityClaimKeys.HalfDouble, badges);
        Assert.Contains(IdentityClaimKeys.TwistHeavy, badges);
    }

    [Fact]
    [Trait("Verifies", "SKILLS-016")]
    public void AChartThatStandsOutNowhereSaysWhatPiucenterSaid()
    {
        var folder = new Folder().AddCharts(20, Geometry(), ("mid6_doubles", 0.6m), ("run", 0.5m));
        var uranium = Folder.Profile(new[] { ("mid6_doubles", 0.1m) },
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
                { ["jack"] = 1, ["twist_far"] = 2, ["10-stair"] = 3 },
            geometry: Geometry());

        var chips = folder.ChipsFor(uranium);

        Assert.Equal(new[] { "jack", "twist_far", "10-stair" },
            IdentityBadges(chips).Where(b => !IdentityClaimKeys.IsGeometryClaim(b)));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-011")]
    public void TheFirstChartInAFolderToCarryABadgeAtAllIsMarkedUnique()
    {
        var folder = new Folder().AddCharts(30, Geometry(), ("jack", 0.5m), ("doublestep", 0.4m));
        var oddOneOut = Folder.Profile(new[] { ("bracket", 0.4m), ("jack", 0.5m) }, geometry: Geometry());

        var chips = folder.ChipsFor(oddOneOut);

        Assert.Equal(new[] { "bracket" }, Badges(chips, IdentityChipKind.Unique));
        Assert.DoesNotContain("jack", Badges(chips, IdentityChipKind.Unique));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-020")]
    public void WholeChartQualitiesRenderWithoutACoverageNumber()
    {
        var folder = new Folder().AddCharts(20, Geometry(tension: 20m), ("run", 0.5m));
        var sustained = Folder.Profile(new[] { ("run", 0.8m) },
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["sustained"] = 1 },
            geometry: Geometry(tension: 141m));

        var chips = folder.ChipsFor(sustained);

        var chip = Assert.Single(chips.Where(c => c.Badge == "sustained"));
        Assert.Null(chip.Detail);
        Assert.NotNull(chips.Single(c => c.Badge == "run").Detail);
    }
}

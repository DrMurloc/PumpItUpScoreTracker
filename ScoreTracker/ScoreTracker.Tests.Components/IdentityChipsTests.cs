using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Web;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class IdentityChipsTests : ComponentTestBase
{
    private IStringLocalizer Localizer => Services.GetRequiredService<IStringLocalizer<App>>();

    private static ChartIdentityRecord Identity(params IdentityChipRecord[] chips)
    {
        return new ChartIdentityRecord(Guid.NewGuid(), chips);
    }

    private static IdentityChipRecord Chip(IdentityChipKind kind, string badge, string display,
        BadgeCategory? family = BadgeCategory.Brackets, decimal? detail = null,
        IdentityTier tier = IdentityTier.Identity, IReadOnlyList<IdentityChipBadge>? badges = null)
    {
        return new IdentityChipRecord(kind, tier, badge, display, family, detail, badges);
    }

    [Fact]
    [Trait("Verifies", "SKILLS-020")]
    public void EachKindCarriesItsOwnClassSoTheClaimsReadApart()
    {
        var chips = IdentityChips.ToCardChips(Identity(
            Chip(IdentityChipKind.Unique, "split", "Splits", BadgeCategory.DoublesTech, 0.4m),
            Chip(IdentityChipKind.Core, "bracket", "Brackets", BadgeCategory.Brackets, 0.5m),
            Chip(IdentityChipKind.Spike, string.Empty, string.Empty, null, 1.3m),
            Chip(IdentityChipKind.Width, IdentityClaimKeys.HalfDouble, "Half-Double", null),
            Chip(IdentityChipKind.LongestRun, IdentityClaimKeys.LongestRun, "Longest run", null, 29m),
            Chip(IdentityChipKind.Twist, IdentityClaimKeys.TwistHeavy, "Twist-heavy", null),
            Chip(IdentityChipKind.Twist, IdentityClaimKeys.Twistless, "Twistless", null),
            Chip(IdentityChipKind.Speed, IdentityClaimKeys.VeryFast, "Very Fast", null),
            Chip(IdentityChipKind.Speed, IdentityClaimKeys.VerySlow, "Very Slow", null),
            Chip(IdentityChipKind.Holds, IdentityClaimKeys.HoldHeavy, "Hold-heavy", null, 0.674m),
            Chip(IdentityChipKind.Holds, IdentityClaimKeys.FewHolds, "Few Holds", null, 0.106m)), false, Localizer);

        Assert.Contains("chip-unique", chips[0].CategoryClass);
        Assert.Contains("badgecat-doublestech", chips[0].CategoryClass);
        Assert.Equal("badgecat-brackets", chips[1].CategoryClass);
        Assert.Contains("chip-spike", chips[2].CategoryClass);
        Assert.Equal("badgecat-doublestech", chips[3].CategoryClass);
        Assert.Equal("badgecat-staminaandruns", chips[4].CategoryClass);
        Assert.Equal("badgecat-twists", chips[5].CategoryClass);
        Assert.Equal("badgecat-staminaandruns", chips[6].CategoryClass);
        Assert.Equal("chip-speed-fast", chips[7].CategoryClass);
        Assert.Equal("chip-speed-slow", chips[8].CategoryClass);
        Assert.Equal("badgecat-tech", chips[9].CategoryClass);
        Assert.Equal("badgecat-staminaandruns", chips[10].CategoryClass);
    }

    [Fact]
    [Trait("Verifies", "SKILLS-020")]
    public void AHoldChipNeverPrintsItsShareEvenWhenNumbersAreOn()
    {
        var chips = IdentityChips.ToCardChips(
            Identity(Chip(IdentityChipKind.Holds, IdentityClaimKeys.HoldHeavy, "Hold-heavy", null, 0.674m)),
            true, Localizer);

        Assert.Null(Assert.Single(chips).Metric);
    }

    [Fact]
    [Trait("Verifies", "SKILLS-015")]
    public void TheHardSectionChipCarriesItsLengthAndBothBadgesFamilies()
    {
        var chips = IdentityChips.ToCardChips(Identity(
            Chip(IdentityChipKind.HardSection, string.Empty, string.Empty, null, 9.75m,
                badges: new[]
                {
                    new IdentityChipBadge("drill", "Drills", BadgeCategory.StaminaAndRuns),
                    new IdentityChipBadge("twist_90", "90° Twists", BadgeCategory.Twists)
                })), false, Localizer);

        var section = Assert.Single(chips);
        Assert.Contains("10", section.Label);
        Assert.Contains("chip-section", section.CategoryClass);
        Assert.Equal(new[] { "Drills", "90° Twists" }, section.Parts!.Select(p => p.Label));
        Assert.Contains("badgecat-staminaandruns", section.Parts![0].CategoryClass);
        Assert.Contains("badgecat-twists", section.Parts![1].CategoryClass);
    }

    [Fact]
    [Trait("Verifies", "SKILLS-001")]
    public void TheTierTravelsToTheCardSoTheGroupsCanBeNamed()
    {
        var chips = IdentityChips.ToCardChips(Identity(
            Chip(IdentityChipKind.Core, "bracket", "Brackets", BadgeCategory.Brackets, 0.5m),
            Chip(IdentityChipKind.Core, "drill", "Drills", BadgeCategory.StaminaAndRuns, 0.4m,
                IdentityTier.Feature)), false, Localizer);

        Assert.True(chips[0].IsIdentity);
        Assert.False(chips[1].IsIdentity);
    }

    [Fact]
    [Trait("Verifies", "SKILLS-014")]
    public void TheSpikeChipCarriesNoFamilyTintAndPrintsItsSignedOffset()
    {
        var chips = IdentityChips.ToCardChips(
            Identity(Chip(IdentityChipKind.Spike, string.Empty, string.Empty, null, 1.3m)), false, Localizer);

        var spike = Assert.Single(chips);
        Assert.DoesNotContain("badgecat-", spike.CategoryClass);
        Assert.Equal("+1.3", spike.Metric);
        Assert.Equal("Difficulty Spike", spike.Label);
    }

    [Fact]
    [Trait("Verifies", "SKILLS-020")]
    public void CoverageOnlyPrintsWhenTheReaderAskedForIt()
    {
        var identity = Identity(Chip(IdentityChipKind.Core, "bracket", "Brackets", BadgeCategory.Brackets, 0.42m));

        Assert.Null(IdentityChips.ToCardChips(identity, false, Localizer).Single().Metric);
        Assert.Equal("42%", IdentityChips.ToCardChips(identity, true, Localizer).Single().Metric);
    }

    [Fact]
    [Trait("Verifies", "SKILLS-020")]
    public void AWholeChartQualityShowsNoCoverageEvenWhenNumbersAreOn()
    {
        var chips = IdentityChips.ToCardChips(
            Identity(Chip(IdentityChipKind.Core, "sustained", "Sustained", BadgeCategory.StaminaAndRuns)),
            true, Localizer);

        Assert.Null(Assert.Single(chips).Metric);
    }

    [Fact]
    public void ArchivedHandTagsRenderNeutralWithNoFamilyClass()
    {
        var chips = IdentityChips.ToArchivedChips(new[] { "Brackets & Runs", "Half-Double" });

        Assert.Equal(2, chips.Count);
        Assert.All(chips, c => Assert.Equal(string.Empty, c.CategoryClass));
        Assert.All(chips, c => Assert.Null(c.Metric));
        Assert.Equal("Brackets & Runs", chips[0].Label);
    }

    [Fact]
    [Trait("Verifies", "SKILLS-001")]
    public void AChartWithNoBankedAnalysisShowsNothingRatherThanAnEmptyRow()
    {
        Assert.Empty(IdentityChips.ToCardChips(null, true, Localizer));
        Assert.Empty(IdentityChips.ToArchivedChips(null));
    }
}

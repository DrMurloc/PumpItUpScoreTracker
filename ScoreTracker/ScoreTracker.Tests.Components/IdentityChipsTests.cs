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

/// <summary>
///     How a chart's identity reaches a card (docs/design/chart-identity.md §3). The kinds have
///     to stay visually distinct: a chip claiming "almost nothing else here has this" and one
///     claiming "this is what the chart is made of" are different statements, and a reader who
///     cannot tell them apart is reading neither.
/// </summary>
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
        // Core is the plain chip: family tint only, no kind marker.
        Assert.Equal("badgecat-brackets", chips[1].CategoryClass);
        Assert.Contains("chip-spike", chips[2].CategoryClass);
        // Every measured claim wears the family it belongs to rather than a hue that only said
        // "we computed this one" (owner, 2026-08-26). Width only ever fires on doubles; a longest
        // run is stamina; a chart that never turns you is a running chart; and the two speed
        // claims take the ends of the Speed list's own ramp.
        Assert.Equal("badgecat-doublestech", chips[3].CategoryClass);
        Assert.Equal("badgecat-staminaandruns", chips[4].CategoryClass);
        Assert.Equal("badgecat-twists", chips[5].CategoryClass);
        Assert.Equal("badgecat-staminaandruns", chips[6].CategoryClass);
        Assert.Equal("chip-speed-fast", chips[7].CategoryClass);
        Assert.Equal("chip-speed-slow", chips[8].CategoryClass);
        // Opposite families for opposite facts about the same measure (owner, 2026-08-29): a
        // hold chart plays as technique, and a chart whose every judgement is a step is a
        // stamina fact by the same reasoning as Twistless.
        Assert.Equal("badgecat-tech", chips[9].CategoryClass);
        Assert.Equal("badgecat-staminaandruns", chips[10].CategoryClass);
    }

    /// <summary>
    ///     The word only, never a number (owner, 2026-08-29: "I don't want numbers until I have
    ///     HIGH confidence in those numbers") — not even behind the Show Skill Metric switch
    ///     that prints every badge coverage.
    /// </summary>
    [Fact]
    [Trait("Verifies", "SKILLS-020")]
    public void AHoldChipNeverPrintsItsShareEvenWhenNumbersAreOn()
    {
        var chips = IdentityChips.ToCardChips(
            Identity(Chip(IdentityChipKind.Holds, IdentityClaimKeys.HoldHeavy, "Hold-heavy", null, 0.674m)),
            true, Localizer);

        Assert.Null(Assert.Single(chips).Metric);
    }

    /// <summary>
    ///     One window, so one chip: the owner's own line for BSPower was "Hardest 10s: Drills
    ///     90 degree twists". Each badge keeps its family inside the shared chip, so merging the
    ///     pair costs nothing a reader could have used.
    /// </summary>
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

    /// <summary>
    ///     The tier reaches the card as a flag, because the card draws the two groups itself —
    ///     one row labelled Identity, one labelled Features.
    /// </summary>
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

    /// <summary>
    ///     The spike is a shape, not a skill. Borrowing a family's colour would file it as one,
    ///     and the number IS the chip rather than an annotation on a badge.
    /// </summary>
    [Fact]
    [Trait("Verifies", "SKILLS-014")]
    public void TheSpikeChipCarriesNoFamilyTintAndPrintsItsSignedOffset()
    {
        var chips = IdentityChips.ToCardChips(
            Identity(Chip(IdentityChipKind.Spike, string.Empty, string.Empty, null, 1.3m)), false, Localizer);

        var spike = Assert.Single(chips);
        Assert.DoesNotContain("badgecat-", spike.CategoryClass);
        Assert.Equal("+1.3", spike.Metric);
        // Named in words: an arrow and a number said nothing to anyone not already told what
        // it meant (owner, 2026-08-26).
        Assert.Equal("Difficulty Spike", spike.Label);
    }

    /// <summary>
    ///     Coverage is meaningless without the folder around it, so it stays behind the
    ///     existing Show Skill Metric preference rather than shouting a bare percentage.
    /// </summary>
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

    /// <summary>
    ///     The Chabala lens's tags map to nothing and must wear nothing: tinting them would
    ///     file the retired vocabulary under the badge families, which is the association the
    ///     rollup's removal exists to end.
    /// </summary>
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

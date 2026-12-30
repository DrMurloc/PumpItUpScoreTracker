using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components;

namespace ScoreTracker.Web.Services;

public static class IdentityChips
{
    public static IReadOnlyList<TierListChartCard.CardSkillChip> ToCardChips(ChartIdentityRecord? identity,
        bool showCoverage, IStringLocalizer localizer)
    {
        if (identity == null || identity.Chips.Count == 0)
            return Array.Empty<TierListChartCard.CardSkillChip>();

        return identity.Chips.Select(chip => ToChip(chip, showCoverage, localizer)).ToArray();
    }

    public static IReadOnlyList<Skill> ToSkills(ChartIdentityRecord? identity, TierListCategory? band,
        IStringLocalizer localizer)
    {
        var skills = (identity?.Chips ?? Array.Empty<IdentityChipRecord>())
            .Where(chip => band == null || chip.Kind != IdentityChipKind.Speed)
            .Select(chip => ToSkill(chip, localizer))
            .ToList();
        if (band is not { } speed) return skills;
        var isClaim = SpeedBandLabels.IsClaim(speed);
        skills.Insert(isClaim ? 0 : skills.Count,
            new Skill(localizer[SpeedBandLabels.KeyOf(speed)].Value, SkillKind.None) { Core = isClaim });
        return skills;
    }

    private static Skill ToSkill(IdentityChipRecord chip, IStringLocalizer localizer)
    {
        var isCore = chip.Tier == IdentityTier.Identity;
        return new Skill(NameOf(chip, localizer), KindOf(FamilyOf(chip)))
        {
            Core = isCore,
            Rare = chip.Kind == IdentityChipKind.Unique,
            Amount = MetricOf(chip, !isCore) is { } metric and not "0%" ? metric : null,
            Parts = PartsOf(chip).Select(part => new SkillPart(localizer[part.DisplayName].Value, KindOf(part.Family)))
                .ToArray()
        };
    }

    public static SkillKind KindOf(BadgeCategory? family)
    {
        return family switch
        {
            BadgeCategory.Brackets => SkillKind.Brackets,
            BadgeCategory.Twists => SkillKind.Twists,
            BadgeCategory.StaminaAndRuns => SkillKind.StaminaAndRuns,
            BadgeCategory.Tech => SkillKind.Tech,
            BadgeCategory.DoublesTech => SkillKind.DoublesTech,
            _ => SkillKind.None
        };
    }

    private static TierListChartCard.CardSkillChip ToChip(IdentityChipRecord chip, bool showCoverage,
        IStringLocalizer localizer)
    {
        var name = NameOf(chip, localizer);
        return new TierListChartCard.CardSkillChip(
            chip.Kind == IdentityChipKind.Unique ? $"✦ {name}" : name,
            ClassFor(chip),
            MetricOf(chip, showCoverage),
            chip.Tier == IdentityTier.Identity,
            chip.Kind == IdentityChipKind.HardSection
                ? PartsOf(chip).Select(b => new TierListChartCard.CardSkillChipPart(
                    localizer[b.DisplayName].Value, BadgeCategoryClasses.For(b.Family))).ToArray()
                : null);
    }

    private static string NameOf(IdentityChipRecord chip, IStringLocalizer localizer)
    {
        return chip.Kind switch
        {
            IdentityChipKind.Spike => localizer["Difficulty Spike"],
            IdentityChipKind.HardSection => localizer["Hardest {0}s:", Seconds(chip.Detail)],
            IdentityChipKind.LongestRun => localizer["Longest run: {0}s", Seconds(chip.Detail)],
            _ => localizer[chip.DisplayName]
        };
    }

    private static BadgeCategory? FamilyOf(IdentityChipRecord chip)
    {
        return chip.Kind switch
        {
            IdentityChipKind.Spike or IdentityChipKind.HardSection or IdentityChipKind.Speed => null,
            IdentityChipKind.LongestRun => BadgeCategory.StaminaAndRuns,
            IdentityChipKind.Width => BadgeCategory.DoublesTech,
            IdentityChipKind.Twist => chip.Badge == IdentityClaimKeys.TwistHeavy
                ? BadgeCategory.Twists
                : BadgeCategory.StaminaAndRuns,
            IdentityChipKind.Holds => chip.Badge == IdentityClaimKeys.HoldHeavy
                ? BadgeCategory.Tech
                : BadgeCategory.StaminaAndRuns,
            _ => chip.Family
        };
    }

    private static string? MetricOf(IdentityChipRecord chip, bool showCoverage)
    {
        return chip.Detail is not { } detail
            ? null
            : chip.Kind switch
            {
                IdentityChipKind.Spike => Signed(detail),
                IdentityChipKind.Unique or IdentityChipKind.Core or IdentityChipKind.Fallback when showCoverage =>
                    Percent(detail),
                _ => null
            };
    }

    private static IReadOnlyList<IdentityChipBadge> PartsOf(IdentityChipRecord chip)
    {
        return chip.Kind == IdentityChipKind.HardSection && chip.Badges != null
            ? chip.Badges
            : Array.Empty<IdentityChipBadge>();
    }

    public static IReadOnlyList<TierListChartCard.CardSkillChip> WithSpeedBand(
        IReadOnlyList<TierListChartCard.CardSkillChip> chips, TierListCategory? band,
        IStringLocalizer localizer)
    {
        if (band == null) return chips;
        var claim = SpeedBandLabels.IsClaim(band.Value);
        var chip = new TierListChartCard.CardSkillChip(
            localizer[SpeedBandLabels.KeyOf(band.Value)].Value,
            SpeedBandLabels.IndexOf(band.Value) == 0 ? "chip-speed-slow" :
            SpeedBandLabels.IndexOf(band.Value) == 4 ? "chip-speed-fast" : "chip-speed-mid",
            null, claim);
        var rest = chips.Where(c => !IsSpeedChip(c)).ToList();
        rest.Insert(claim ? 0 : rest.Count, chip);
        return rest;
    }

    public static bool IsSpeedChip(TierListChartCard.CardSkillChip chip)
    {
        return chip.CategoryClass.StartsWith("chip-speed-", StringComparison.Ordinal);
    }

    public static IReadOnlyList<TierListChartCard.CardSkillChip> ToArchivedChips(IReadOnlyList<string>? tags)
    {
        return tags == null
            ? Array.Empty<TierListChartCard.CardSkillChip>()
            : tags.Select(tag => new TierListChartCard.CardSkillChip(tag, string.Empty, null)).ToArray();
    }

    private static string ClassFor(IdentityChipRecord chip)
    {
        var family = BadgeCategoryClasses.For(FamilyOf(chip));
        var kind = chip.Kind switch
        {
            IdentityChipKind.Spike => "chip-spike",
            IdentityChipKind.HardSection => "chip-section",
            IdentityChipKind.Speed => chip.Badge == IdentityClaimKeys.VeryFast ? "chip-speed-fast" : "chip-speed-slow",
            IdentityChipKind.Unique => "chip-unique",
            IdentityChipKind.Fallback => "chip-fallback",
            _ => string.Empty
        };
        return string.Join(' ', new[] { family, kind }.Where(c => c.Length > 0));
    }

    private static string Percent(decimal coverage)
    {
        return $"{(int)Math.Round(coverage * 100)}%";
    }

    private static int Seconds(decimal? duration)
    {
        return duration == null ? 0 : (int)Math.Round(duration.Value);
    }

    private static string Signed(decimal peakiness)
    {
        return peakiness >= 0 ? $"+{peakiness:0.#}" : $"{peakiness:0.#}";
    }
}

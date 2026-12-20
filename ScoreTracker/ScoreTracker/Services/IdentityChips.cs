using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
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

    private static TierListChartCard.CardSkillChip ToChip(IdentityChipRecord chip, bool showCoverage,
        IStringLocalizer localizer)
    {
        var identity = chip.Tier == IdentityTier.Identity;
        switch (chip.Kind)
        {
            case IdentityChipKind.Spike:
                return new TierListChartCard.CardSkillChip(
                    localizer["Difficulty Spike"].Value, "chip-spike",
                    chip.Detail == null ? null : Signed(chip.Detail.Value), identity);

            case IdentityChipKind.HardSection:
                return new TierListChartCard.CardSkillChip(
                    localizer["Hardest {0}s:", Seconds(chip.Detail)].Value, "chip-section", null, identity,
                    (chip.Badges ?? Array.Empty<IdentityChipBadge>())
                    .Select(b => new TierListChartCard.CardSkillChipPart(
                        localizer[b.DisplayName].Value, BadgeCategoryClasses.For(b.Family)))
                    .ToArray());

            case IdentityChipKind.LongestRun:
                return new TierListChartCard.CardSkillChip(
                    localizer["Longest run: {0}s", Seconds(chip.Detail)].Value,
                    BadgeCategoryClasses.For(BadgeCategory.StaminaAndRuns), null, identity);

            case IdentityChipKind.Width:
                return new TierListChartCard.CardSkillChip(
                    localizer[chip.DisplayName].Value,
                    BadgeCategoryClasses.For(BadgeCategory.DoublesTech), null, identity);

            case IdentityChipKind.Speed:
                return new TierListChartCard.CardSkillChip(
                    localizer[chip.DisplayName].Value,
                    chip.Badge == IdentityClaimKeys.VeryFast ? "chip-speed-fast" : "chip-speed-slow",
                    null, identity);

            case IdentityChipKind.Twist:
                return new TierListChartCard.CardSkillChip(
                    localizer[chip.DisplayName].Value,
                    BadgeCategoryClasses.For(chip.Badge == IdentityClaimKeys.TwistHeavy
                        ? BadgeCategory.Twists
                        : BadgeCategory.StaminaAndRuns),
                    null, identity);

            case IdentityChipKind.Holds:
                return new TierListChartCard.CardSkillChip(
                    localizer[chip.DisplayName].Value,
                    BadgeCategoryClasses.For(chip.Badge == IdentityClaimKeys.HoldHeavy
                        ? BadgeCategory.Tech
                        : BadgeCategory.StaminaAndRuns),
                    null, identity);

            case IdentityChipKind.Unique:
                return new TierListChartCard.CardSkillChip(
                    $"✦ {localizer[chip.DisplayName].Value}", ClassFor(chip),
                    showCoverage && chip.Detail != null ? Percent(chip.Detail.Value) : null, identity);

            default:
                return new TierListChartCard.CardSkillChip(
                    localizer[chip.DisplayName].Value, ClassFor(chip),
                    showCoverage && chip.Detail != null ? Percent(chip.Detail.Value) : null, identity);
        }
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
        var family = BadgeCategoryClasses.For(chip.Family);
        var kind = chip.Kind switch
        {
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

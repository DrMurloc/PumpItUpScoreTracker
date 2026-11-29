using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts;

public sealed record PumbilityLevelChange(
    Phoenix2PumbilityLevel From,
    Phoenix2PumbilityLevel To,
    double OldPool,
    double NewPool)
{
    private static readonly IReadOnlySet<string> TotalPumbilityGems = Phoenix2TitleList.BuildList()
        .OfType<Phoenix2PumbilityTitle>()
        .Where(t => t.Pool == PumbilityPool.Total)
        .Select(t => t.Name.ToString())
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    public static PumbilityLevelChange? TryFrom(MixEnum mix, IEnumerable<PlayerMilestoneRecord> milestones)
    {
        if (!mix.UsesPhoenix2Pumbility()) return null;

        var records = milestones as IReadOnlyCollection<PlayerMilestoneRecord> ?? milestones.ToArray();
        var gain = records.FirstOrDefault(m =>
            m is { Kind: MilestoneKind.PumbilityGain, OldValue: not null, NewValue: not null });
        if (gain == null) return null;

        var from = Phoenix2PumbilityLevel.From(mix, gain.OldValue!.Value);
        var to = Phoenix2PumbilityLevel.From(mix, gain.NewValue!.Value);
        if (to.Index <= from.Index) return null;

        var completedAGem = records.Any(m =>
            m.Kind == MilestoneKind.TitleCompleted && m.Title is { } title &&
            TotalPumbilityGems.Contains(title));
        return completedAGem
            ? null
            : new PumbilityLevelChange(from, to, gain.OldValue.Value, gain.NewValue.Value);
    }

    public static string LabelFor(Phoenix2PumbilityLevel level)
    {
        if (level.Gem is not { } gem) return string.Empty;
        var name = gem.ToString().Replace("[P.B] ", "");
        return level.Level is { } lv ? $"{name} LV.{lv}" : name;
    }

    public string CrossingText()
    {
        if (!From.IsRanked) return LabelFor(To);
        var to = From.Gem is { } fromGem && To.Gem is { } toGem && fromGem == toGem && To.Level is { } level
            ? $"LV.{level}"
            : LabelFor(To);
        return $"{LabelFor(From)} → {to}";
    }
}

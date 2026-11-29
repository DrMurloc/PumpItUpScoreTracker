using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record HardmodeRung(PumbilityPool Pool, string Title, int Threshold);

public static class HardmodeLadders
{
    private static readonly (PumbilityPool Pool, MilestoneKind Kind)[] Pools =
    {
        (PumbilityPool.Total, MilestoneKind.HardmodePumbilityGain),
        (PumbilityPool.Singles, MilestoneKind.HardmodeSinglesPumbilityGain),
        (PumbilityPool.Doubles, MilestoneKind.HardmodeDoublesPumbilityGain)
    };

    public static IReadOnlyList<HardmodeRung> RungsCrossed(MixEnum mix,
        IEnumerable<PlayerMilestoneRecord> milestones)
    {
        if (mix != MixEnum.Phoenix2) return Array.Empty<HardmodeRung>();

        var records = milestones as IReadOnlyCollection<PlayerMilestoneRecord> ?? milestones.ToArray();
        var crossed = new List<HardmodeRung>();
        foreach (var (pool, kind) in Pools)
        {
            if (Span(records, kind) is not { } move) continue;
            crossed.AddRange(Phoenix2TitleList.BuildList().OfType<Phoenix2PumbilityTitle>()
                .Where(t => t.Pool == pool && t.CompletionRequired > move.Old && t.CompletionRequired <= move.New)
                .OrderBy(t => t.CompletionRequired)
                .Select(t => new HardmodeRung(pool, t.Name.ToString(), t.CompletionRequired)));
        }

        return crossed;
    }

    public static PumbilityLevelChange? LevelChange(MixEnum mix, IEnumerable<PlayerMilestoneRecord> milestones)
    {
        if (mix != MixEnum.Phoenix2) return null;

        var records = milestones as IReadOnlyCollection<PlayerMilestoneRecord> ?? milestones.ToArray();
        if (Span(records, MilestoneKind.HardmodePumbilityGain) is not { } move) return null;

        var from = Phoenix2PumbilityLevel.From(mix, move.Old);
        var to = Phoenix2PumbilityLevel.From(mix, move.New);
        if (to.Index <= from.Index) return null;

        return RungsCrossed(mix, records).Any(r => r.Pool == PumbilityPool.Total)
            ? null
            : new PumbilityLevelChange(from, to, move.Old, move.New);
    }

    private static (double Old, double New)? Span(IEnumerable<PlayerMilestoneRecord> records, MilestoneKind kind)
    {
        var moved = records
            .Where(m => m.Kind == kind && m is { OldValue: not null, NewValue: not null })
            .OrderBy(m => m.OccurredAt)
            .ToArray();
        return moved.Length == 0 ? null : (moved[0].OldValue!.Value, moved[^1].NewValue!.Value);
    }
}

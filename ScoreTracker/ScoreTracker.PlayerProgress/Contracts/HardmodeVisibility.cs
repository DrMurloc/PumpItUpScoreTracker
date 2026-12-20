using ScoreTracker.PlayerProgress.Contracts.Events;

namespace ScoreTracker.PlayerProgress.Contracts;

public static class HardmodeVisibility
{
    public static bool IsHardmode(MilestoneKind kind)
    {
        return kind is MilestoneKind.HardmodePumbilityGain or MilestoneKind.HardmodeSinglesPumbilityGain
            or MilestoneKind.HardmodeDoublesPumbilityGain;
    }

    public static bool Carries(ScoreHighlightsCapturedEvent e)
    {
        return e.Milestones.Any(m => IsHardmode(m.Kind)) ||
               e.Changes.Any(c => c.Flags.HasFlag(HighlightFlags.HardmodeTop50));
    }

    public static HighlightFlags Strip(HighlightFlags flags)
    {
        return flags & ~HighlightFlags.HardmodeTop50;
    }

    public static HighlightDetail? Strip(HighlightDetail? detail)
    {
        return detail == null ? null : detail with { HardmodeGain = null, HardmodeRank = null };
    }

    public static IReadOnlyList<PlayerMilestoneRecord> Strip(IEnumerable<PlayerMilestoneRecord> milestones)
    {
        return milestones.Where(m => !IsHardmode(m.Kind)).ToArray();
    }

    public static ScoreHighlightRecord Strip(ScoreHighlightRecord highlight)
    {
        return highlight with { Flags = Strip(highlight.Flags), Detail = Strip(highlight.Detail) };
    }

    public static ScoreHighlightsCapturedEvent Strip(ScoreHighlightsCapturedEvent e)
    {
        return e with
        {
            Changes = e.Changes.Select(c => c with { Flags = Strip(c.Flags), Detail = Strip(c.Detail) }).ToArray(),
            Milestones = Strip(e.Milestones)
        };
    }
}

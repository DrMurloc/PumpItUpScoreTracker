using ScoreTracker.PlayerProgress.Contracts;

namespace ScoreTracker.Web.Services;

internal static class SessionMilestones
{
    private static readonly HashSet<MilestoneKind> RunningValues = new()
    {
        MilestoneKind.PumbilityGain,
        MilestoneKind.SinglesPumbilityGain,
        MilestoneKind.DoublesPumbilityGain,
        MilestoneKind.SinglesCompetitiveGain,
        MilestoneKind.DoublesCompetitiveGain,
        MilestoneKind.OfficialPumbilityRank,
        MilestoneKind.HardmodePumbilityGain,
        MilestoneKind.HardmodeSinglesPumbilityGain,
        MilestoneKind.HardmodeDoublesPumbilityGain
    };

    public static IReadOnlyList<PlayerMilestoneRecord> Collapse(IEnumerable<PlayerMilestoneRecord> milestones)
    {
        var all = milestones.ToArray();
        var collapsed = new List<PlayerMilestoneRecord>();

        foreach (var run in all.Where(m => RunningValues.Contains(m.Kind)).GroupBy(m => (m.Kind, Board(m))))
        {
            var ordered = run.OrderBy(m => m.OccurredAt).ToArray();
            collapsed.Add(ordered[^1] with { OldValue = ordered[0].OldValue });
        }

        foreach (var folder in all.Where(m => m.Kind == MilestoneKind.FolderProgress)
                     .GroupBy(m => FolderProgressDetail.TryParse(m.Detail)?.Folder ?? m.Detail))
            collapsed.AddRange(SpanFolder(folder.OrderBy(m => m.OccurredAt).ToArray()));

        collapsed.AddRange(all.Where(m => !RunningValues.Contains(m.Kind) && m.Kind != MilestoneKind.FolderProgress));
        return collapsed;
    }

    private static string? Board(PlayerMilestoneRecord milestone)
    {
        return milestone.Kind == MilestoneKind.OfficialPumbilityRank ? milestone.Detail : null;
    }

    private static IEnumerable<PlayerMilestoneRecord> SpanFolder(IReadOnlyList<PlayerMilestoneRecord> ordered)
    {
        var details = ordered.Select(m => FolderProgressDetail.TryParse(m.Detail)).ToArray();
        if (ordered.Count == 1 || details.Any(d => d == null)) return ordered;

        var last = details[^1]!;
        var fromTier = details.FirstOrDefault(d => d!.TierMoved)?.FromTier;
        var fromGrade = details.FirstOrDefault(d => d!.GradeMoved)?.FromGrade;
        var spanned = last with
        {
            FromTier = fromTier < last.Tier ? fromTier : null,
            FromGrade = fromGrade < last.Grade ? fromGrade : null
        };
        return new[] { ordered[^1] with { Detail = spanned.Format() } };
    }
}

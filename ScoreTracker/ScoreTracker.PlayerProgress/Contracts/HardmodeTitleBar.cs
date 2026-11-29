using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record HardmodeTitleBar(
    PumbilityPool Pool,
    string Title,
    double OldPercent,
    double NewPercent,
    double Current,
    double Required);

public static class HardmodeTitleBars
{
    public static IReadOnlyList<HardmodeTitleBar> From(MixEnum mix,
        IEnumerable<PlayerMilestoneRecord> milestones)
    {
        if (mix != MixEnum.Phoenix2) return Array.Empty<HardmodeTitleBar>();

        var records = milestones as IReadOnlyCollection<PlayerMilestoneRecord> ?? milestones.ToArray();
        var bars = new List<HardmodeTitleBar>();
        Add(PumbilityPool.Total, MilestoneKind.HardmodePumbilityGain);
        Add(PumbilityPool.Singles, MilestoneKind.HardmodeSinglesPumbilityGain);
        Add(PumbilityPool.Doubles, MilestoneKind.HardmodeDoublesPumbilityGain);
        return bars;

        void Add(PumbilityPool pool, MilestoneKind kind)
        {
            var moved = records
                .Where(m => m.Kind == kind && m is { OldValue: not null, NewValue: not null })
                .OrderBy(m => m.OccurredAt)
                .ToArray();
            if (moved.Length == 0) return;

            var oldValue = moved.First().OldValue!.Value;
            var newValue = moved.Last().NewValue!.Value;

            var rungs = Phoenix2TitleList.BuildList().OfType<Phoenix2PumbilityTitle>()
                .Where(t => t.Pool == pool)
                .OrderBy(t => t.CompletionRequired)
                .ToArray();
            if (rungs.Length == 0) return;

            var next = rungs.FirstOrDefault(t => t.CompletionRequired > newValue);
            var floor = rungs.LastOrDefault(t => t.CompletionRequired <= newValue)?.CompletionRequired ?? 0;
            var required = next?.CompletionRequired ?? rungs[^1].CompletionRequired;
            var title = next?.Name.ToString() ?? rungs[^1].Name.ToString();

            var span = required - floor;
            bars.Add(new HardmodeTitleBar(pool, title,
                Percent(oldValue, floor, span), Percent(newValue, floor, span), newValue, required));
        }
    }

    private static double Percent(double value, double floor, double span)
    {
        return span <= 0 ? 1 : Math.Clamp((value - floor) / span, 0, 1);
    }
}

using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models.Titles;

public static class TitleExclusivity
{
    public static Name? GroupOf(Title title)
    {
        return title is Phoenix2PumbilityTitle pumbility ? (Name?)$"PUMBILITY {pumbility.Pool}" : null;
    }

    public static int RankIn(Title title)
    {
        return title is Phoenix2PumbilityTitle pumbility ? pumbility.CompletionRequired : 0;
    }

    public static IReadOnlyList<TTitle> HighestOnly<TTitle>(IEnumerable<TTitle> held,
        Func<TTitle, Title> resolve)
    {
        var all = held as IReadOnlyList<TTitle> ?? held.ToArray();
        var best = new Dictionary<Name, int>();
        foreach (var item in all)
        {
            var title = resolve(item);
            if (GroupOf(title) is not { } group) continue;
            var rank = RankIn(title);
            if (!best.TryGetValue(group, out var standing) || rank > standing) best[group] = rank;
        }

        return all.Where(item =>
        {
            var title = resolve(item);
            return GroupOf(title) is not { } group || RankIn(title) >= best[group];
        }).ToArray();
    }
}

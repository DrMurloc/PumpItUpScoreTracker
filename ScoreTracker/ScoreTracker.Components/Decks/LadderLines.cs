using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

internal sealed class LadderLines
{
    private readonly Dictionary<string, (int At, bool IsLeft)> _places = [];

    public LadderLines(IReadOnlyList<DeckKey> keys)
    {
        var (week, together, daily) = (keys.Where(key => !key.Daily && key.Chart.Type != ChartType.CoOp).ToArray(), keys.Where(key => !key.Daily && key.Chart.Type == ChartType.CoOp).ToArray(), keys.Where(key => key.Daily).ToArray());
        foreach (var level in week.GroupBy(key => (int)key.Chart.Level).OrderByDescending(level => level.Key))
        {
            var sides = level.ToLookup(key => key.Chart.Type.Category() == ChartTypeCategory.Single);
            Add(sides[true].ToArray(), sides[false].ToArray());
        }

        if (together.Length > 0) Add(together.Where((_, at) => at % 2 == 0).ToArray(), together.Where((_, at) => at % 2 == 1).ToArray());
        if (daily.Length == 0) return;
        DayAt = Height;
        Add([], daily);
    }

    public int? DayAt { get; }

    public int Height { get; private set; }

    public (int At, bool IsLeft) PlaceOf(DeckKey key) => _places[key.Id];

    private void Add(IReadOnlyList<DeckKey> left, IReadOnlyList<DeckKey> right)
    {
        for (var i = 0; i < left.Count; i++) _places[left[i].Id] = (Height + i, true);
        for (var i = 0; i < right.Count; i++) _places[right[i].Id] = (Height + i, false);
        Height += Math.Max(1, Math.Max(left.Count, right.Count));
    }
}

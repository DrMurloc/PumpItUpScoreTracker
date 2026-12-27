using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

internal sealed record LadderLevel(int At, int Number, string? Word);

internal sealed class LadderLines
{
    public const string CoOp = "coop";
    public const string Day = "day";

    private readonly Dictionary<string, (int At, bool IsLeft)> _places = [];
    private readonly List<LadderLevel> _levels = [];

    public LadderLines(IReadOnlyList<DeckKey> keys)
    {
        var (week, together, daily) = (keys.Where(key => !key.Daily && key.Chart.Type != ChartType.CoOp).ToArray(), keys.Where(key => !key.Daily && key.Chart.Type == ChartType.CoOp).ToArray(), keys.Where(key => key.Daily).ToArray());
        if (week.Length > 0)
            for (int level = week.Max(key => (int)key.Chart.Level), lowest = week.Min(key => (int)key.Chart.Level); level >= lowest; level--)
            {
                var sides = week.Where(key => key.Chart.Level == level).ToLookup(key => key.Chart.Type.Category() == ChartTypeCategory.Single);
                Add(level, null, sides[true].ToArray(), sides[false].ToArray());
            }

        if (together.Length > 0) Add(0, CoOp, together.Where((_, at) => at % 2 == 0).ToArray(), together.Where((_, at) => at % 2 == 1).ToArray());
        if (daily.Length > 0) Add(0, Day, [], daily);
    }

    public IReadOnlyList<LadderLevel> Levels => _levels;

    public int Height { get; private set; }

    public (int At, bool IsLeft) PlaceOf(DeckKey key) => _places[key.Id];

    private void Add(int number, string? word, IReadOnlyList<DeckKey> left, IReadOnlyList<DeckKey> right)
    {
        _levels.Add(new LadderLevel(Height, number, word));
        for (var i = 0; i < left.Count; i++) _places[left[i].Id] = (Height + i, true);
        for (var i = 0; i < right.Count; i++) _places[right[i].Id] = (Height + i, false);
        Height += Math.Max(1, Math.Max(left.Count, right.Count));
    }
}

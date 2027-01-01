namespace ScoreTracker.Catalog.Domain.Patches;

internal sealed record RisePairs(IReadOnlyDictionary<int, int> RiseOf, IReadOnlyList<(int Arcade, IReadOnlyList<int> Rise)> Open, IReadOnlyList<int> Left)
{
    private const int MostLevelsApart = 1;
    private const int StillNear = 2;

    public static RisePairs Of(IEnumerable<int> arcadeLevels, IEnumerable<int> riseLevels)
    {
        var (arcade, rise) = (arcadeLevels.Order().ToArray(), riseLevels.Order().ToArray());
        var best = new int[arcade.Length + 1, rise.Length + 1];
        for (var i = arcade.Length - 1; i >= 0; i--)
            for (var j = rise.Length - 1; j >= 0; j--)
                best[i, j] = Math.Max(Math.Max(best[i + 1, j], best[i, j + 1]), Taken(i, j));

        var pairs = new Dictionary<int, int>();
        for (var (i, j) = (0, 0); i < arcade.Length && j < rise.Length;)
            if (best[i, j] == Taken(i, j)) pairs[arcade[i++]] = rise[j++];
            else if (best[i, j] == best[i + 1, j]) i++;
            else j++;

        var left = rise.Except(pairs.Values).ToArray();
        var open = arcade.Where(level => !pairs.ContainsKey(level)).Select(level => (Arcade: level, Rise: (IReadOnlyList<int>)left.Where(other => Math.Abs(level - other) <= StillNear).ToArray())).Where(each => each.Rise.Count > 0).ToArray();
        return new RisePairs(pairs, open, left.Except(open.SelectMany(each => each.Rise)).ToArray());

        int Taken(int i, int j) => Math.Abs(arcade[i] - rise[j]) switch { 0 => 2 + best[i + 1, j + 1], <= MostLevelsApart => 1 + best[i + 1, j + 1], _ => -1 };
    }
}

using ScoreTracker.Components;

namespace ScoreTracker.Web.Components.Account.Settings;

public static class PlacesFarApart
{
    public const int Shown = 5;

    public static IReadOnlyList<T> Spread<T>(IReadOnlyList<T> all, int most)
    {
        return all.Count <= most ? all : Enumerable.Range(0, most).Select(at => all[at * (all.Count - 1) / Math.Max(1, most - 1)]).ToArray();
    }

    public static bool HasPlace(ScoreShown score) => score.Standing is { HasCohort: true };

    public static IReadOnlyList<ScoreShown> Among(IReadOnlyList<ScoreShown> scores)
    {
        var left = scores.Where(HasPlace).OrderByDescending(PercentOf).ThenByDescending(score => (int)score.Chart.Level).ToList();
        if (left.Count <= Shown) return left.Concat(Spread(scores.Where(score => !HasPlace(score)).ToArray(), Shown - left.Count)).ToArray();

        var (highest, lowest) = (PercentOf(left[0]), PercentOf(left[^1]));
        var picked = new List<ScoreShown>();
        var wanted = Enumerable.Range(0, Shown).Select(at => highest - (highest - lowest) * at / (Shown - 1)).ToList();

        Pick(wanted[0], left);
        Pick(wanted[^1], left);
        foreach (var glow in new[] { BubbleGlow.Rare, BubbleGlow.Held })
        {
            var lit = left.Where(score => score.Glow == glow).ToArray();
            if (lit.Length > 0 && picked.All(score => score.Glow != glow)) Pick(wanted.MinBy(percent => lit.Min(score => Off(score, percent))), lit);
        }

        foreach (var percent in wanted.ToArray()) Pick(percent, left);
        return picked.OrderByDescending(PercentOf).ToArray();

        void Pick(double percent, IEnumerable<ScoreShown> from)
        {
            var nearest = from.MinBy(score => Off(score, percent))!;
            wanted.Remove(percent);
            left.Remove(nearest);
            picked.Add(nearest);
        }
    }

    private static double PercentOf(ScoreShown score) => score.Standing!.Percentile!.Value;

    private static double Off(ScoreShown score, double percent) => Math.Abs(PercentOf(score) - percent);
}

using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

internal static class UnderWords
{
    private const int Always = int.MaxValue;
    private const double InRem = .75;
    private const double NextTo = 3;
    private const double Edge = 5;

    private static readonly int[] First = [3, 2];
    private static readonly int[] Next = [2, 3, 5, 7];

    public static RenderFragment Drawn(IReadOnlyList<(string Words, double At)> steps, bool reachesTheEnds) => builder =>
    {
        var shown = steps.Where(step => step.Words.Length > 0).ToArray();
        if (shown.Length == 0) return;
        var ranks = RanksOf(shown.Length);
        var need = shown.Max(step => Letters.Ems(step.Words)) * (reachesTheEnds ? 1.5 : 1.05) * InRem + (reachesTheEnds ? .875 : .25);
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "x");
        builder.AddAttribute(2, "aria-hidden", "true");
        builder.AddAttribute(3, "translate", "no");
        for (var i = 0; i < shown.Length; i++)
        {
            var (words, at) = shown[i];
            var room = ranks[i] < Always ? $";--gap:{(GapAt(shown, ranks, i) / 100).ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)};--need:{need.Rem()}"
                : i == 0 && shown.Length > 1 ? $";--gap:1;--need:{((Letters.Ems(words) + Letters.Ems(shown[^1].Words)) * .79 + .5).Rem()}"
                : "";
            builder.OpenElement(4, "span");
            var edge = Math.Min(Edge, Letters.Ems(words) * NextTo);
            builder.AddAttribute(5, "data-end", !reachesTheEnds ? null : i == 0 && at < edge ? "first" : i == shown.Length - 1 && 100 - at < edge ? "last" : null);
            builder.AddAttribute(6, "style", $"--x:{at.Percent()}{room}");
            builder.AddContent(7, words);
            builder.CloseElement();
        }

        builder.CloseElement();
    };

    private static double GapAt((string Words, double At)[] shown, int[] ranks, int i)
    {
        var before = Enumerable.Range(1, i).Select(back => i - back).First(j => ranks[j] >= ranks[i]);
        var after = Enumerable.Range(i + 1, shown.Length - i - 1).First(j => ranks[j] >= ranks[i]);
        return Math.Min(shown[i].At - shown[before].At, shown[after].At - shown[i].At);
    }

    private static int[] RanksOf(int count)
    {
        var steps = new List<int>();
        for (var rest = count - 1; rest > 1;)
        {
            var by = (steps.Count == 0 ? First : Next).FirstOrDefault(each => rest % each == 0);
            if (by == 0) break;
            steps.Add(rest /= by);
        }

        var isEven = steps.Count > 0 && steps[^1] == 1;
        return Enumerable.Range(0, count).Select(at => at == 0 || at == count - 1 ? Always : isEven ? steps.First(step => at % step == 0) : HalvesOf(count - 1 - at)).ToArray();
    }

    private static int HalvesOf(int fromTheEnd)
    {
        var rank = 1;
        while (fromTheEnd % (rank * 2) == 0) rank *= 2;
        return rank;
    }
}

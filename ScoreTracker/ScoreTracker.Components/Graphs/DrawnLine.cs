using System.Globalization;
using System.Text;

namespace ScoreTracker.Components;

internal sealed class DrawnLine
{
    public DrawnLine(GraphLine line, int series, int dash)
    {
        (Name, Look, Color, Series, Dash) = (line.Name, line.Look, line.Color, series, dash);
        Points = IsBand
            ? line.Points.Chunk(2).Select(pair => pair is [{ } low, { } high] && double.IsFinite(low) && double.IsFinite(high) ? new Reach(low, high) : null).ToArray()
            : line.Points.Select(point => point is { } number && double.IsFinite(number) ? new Reach(number, number) : null).ToArray();
        Last = Points.Count - 1;
        while (Last >= 0 && Points[Last] == null) Last--;
    }

    public string Name { get; }

    public LineLook Look { get; }

    public string Color { get; }

    public string Ink => InCss.Color(Color);

    public int Series { get; }

    public int Dash { get; }

    public IReadOnlyList<Reach?> Points { get; }

    public int Last { get; }

    public bool IsBand => Look == LineLook.Band;

    public int? DashMark => Dash > 0 ? Dash : null;

    public Reach? this[int step] => step >= 0 && step < Points.Count ? Points[step] : null;

    public IEnumerable<IReadOnlyList<int>> Runs
    {
        get
        {
            var run = new List<int>();
            for (var step = 0; step <= Points.Count; step++)
            {
                if (this[step] != null)
                {
                    run.Add(step);
                    continue;
                }

                if (run.Count > 0) yield return run;
                run = [];
            }
        }
    }

    public string Way(IReadOnlyList<int> run, Func<int, double> left, Func<double, double> top)
    {
        var way = new StringBuilder();
        foreach (var step in run)
        {
            var (x, y) = (left(step).Plain(), top(Points[step]!.High).Plain());
            way.Append(way.Length == 0 ? $"M{x} {y}" : Look == LineLook.Step ? $"H{x}V{y}" : $"L{x} {y}");
        }

        if (IsBand) way.Append(string.Concat(run.Reverse().Select(step => $"L{left(step).Plain()} {top(Points[step]!.Low).Plain()}"))).Append('Z');
        return way.ToString();
    }

    public static string TinyWay(IReadOnlyList<int> run, Func<int, (double X, double Y)> spot) =>
        string.Concat(run.Select((step, at) => spot(step) is var (x, y) ? string.Create(CultureInfo.InvariantCulture, $"{(at == 0 ? 'M' : 'L')}{x:0.#} {y:0.#}") : ""));

    internal sealed record Reach(double Low, double High);
}

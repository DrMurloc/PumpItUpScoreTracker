using System.Globalization;

namespace ScoreTracker.Components;

internal sealed class Scale
{
    private const int Pieces = 4;
    private const double Nearly = .999;
    private const double Close = 1e-6;
    private const int Decimals = 6;

    private static readonly double[] Round = [1, 2, 2.5, 5, 10];

    private readonly Axis _axis;

    private Scale(Axis axis, double from, double to, bool areWhole)
    {
        _axis = axis;
        From = from;
        To = to;
        var marks = axis.Marks.Count > 0 ? axis.Marks : Steps(from, to).Where(number => !areWhole || double.IsInteger(number)).Select(number => new GraphMark(number, "")).ToArray();
        var decimals = axis.HasCents || axis.Write == Written.Level ? marks.Select(mark => DecimalsOf(mark.At)).DefaultIfEmpty().Max() : (int?)null;
        Marks = marks.Select(mark => (mark.At, mark.Words.Length > 0 ? mark.Words : decimals is { } many ? mark.At.ToString($"N{many}", CultureInfo.CurrentCulture) : axis.Say(mark.At))).ToArray();
    }

    public double From { get; }

    public double To { get; }

    public IReadOnlyList<(double At, string Words)> Marks { get; }

    public static Scale FromZero(Axis axis, IReadOnlyCollection<double> numbers)
    {
        var all = All(axis, numbers);
        var (low, high) = (all.Append(axis.From ?? 0).Min(), all.Append(axis.To ?? 0).Max());
        return new Scale(axis, low, low < high ? high : low + 1, numbers.All(double.IsInteger));
    }

    public static Scale Around(Axis axis, IReadOnlyCollection<double> numbers)
    {
        var (all, areWhole) = (All(axis, numbers), numbers.All(double.IsInteger));
        var (from, to) = (all.Any(number => number < axis.From) ? null : axis.From, all.Any(number => number > axis.To) ? null : axis.To);
        var (low, high) = (from ?? all.DefaultIfEmpty().Min(), to ?? all.DefaultIfEmpty(1).Max());
        if (from == null || to == null) (low, high) = Rounded(low, high, areWhole);
        return new Scale(axis, from ?? low, to ?? high, areWhole);
    }

    public string Say(double number) => _axis.Say(number);

    public string WordsOf(GraphMark mark)
    {
        var number = _axis.HasCents && double.IsInteger(mark.At) ? Written.Number(mark.At) : _axis.Say(mark.At);
        return mark.Words.Length == 0 ? number : Marks.Any(each => Math.Abs(each.At - mark.At) < Close) ? mark.Words : $"{mark.Words}: {number}";
    }

    public double Top(double number) => Share(_axis.Flip ? number - From : To - number);

    public double Left(double number) => Share(number - From);

    public double Within(double number) => Math.Clamp(number, From, To);

    private static double[] All(Axis axis, IReadOnlyCollection<double> numbers) => [.. numbers, .. axis.Marks.Select(mark => mark.At)];

    private static (double Low, double High) Rounded(double low, double high, bool areWhole)
    {
        if (low >= high)
        {
            var around = Math.Max(Math.Pow(10, Math.Floor(Math.Log10(Math.Abs(low))) - 1), areWhole ? 1 : 0);
            (low, high) = (low < 0 ? low - around : Math.Max(0, low - around), low + around);
        }

        for (double by = 0, next = StepFor(low, high); next > by; next = StepFor(low, high))
        {
            by = next;
            (low, high) = (Math.Round(Math.Floor(low / by + Close) * by, Decimals), Math.Round(Math.Ceiling(high / by - Close) * by, Decimals));
        }

        return (low, high);
    }

    private double Share(double part) => 100 * part / (To - From is 0 ? 1 : To - From);

    private static double StepFor(double from, double to)
    {
        var rough = (to - from) / Pieces;
        var size = Math.Pow(10, Math.Floor(Math.Log10(rough)));
        return Round.First(step => step * size >= rough * Nearly) * size;
    }

    private static IEnumerable<double> Steps(double from, double to)
    {
        if (to <= from) return [from];
        var by = StepFor(from, to);
        var first = Math.Ceiling(from / by - Close);
        return Enumerable.Range(0, (int)Math.Floor(to / by + Close - first) + 1).Select(step => Math.Round((first + step) * by, Decimals));
    }

    private static int DecimalsOf(double number) => Enumerable.Range(0, Decimals).FirstOrDefault(many => Math.Abs(number - Math.Round(number, many)) < Close, Decimals);
}

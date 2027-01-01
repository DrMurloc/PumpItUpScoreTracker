using System.Globalization;

namespace ScoreTracker.Components;

internal sealed record RowTracks
{
    private const double Picture = 4.75;
    private const double Name = 9.5;
    private const double Edge = .75;
    private const double BesideAMark = 1.875;
    private const double Score = 8.5;
    private const double Worth = 3.5;
    private const double Button = 3;
    private const double AnyEnd = 6;
    private const double Figures = 4.25;
    private const double Words = 8.25;
    private const double Line = 13.25;
    private const double NameOfAMix = 6.5;
    private const int Last = 50;

    public required IReadOnlyList<Column<ChartItem>> Columns { get; init; }

    public Column<ChartItem>? Sorted { get; init; }

    public double Bubble { get; init; }

    public bool HasMarks { get; init; }

    public bool HasTrails { get; init; }

    public bool NamesMixes { get; init; }

    public bool HasScores { get; init; }

    public bool HasWorth { get; init; }

    public bool HasButtons { get; init; }

    public bool HasEndOfItsOwn { get; init; }

    public string Written
    {
        get
        {
            var hasEnd = HasButtons || HasEndOfItsOwn;
            var bubble = Bubble + (HasMarks ? BesideAMark : Edge);
            var score = !HasScores ? 0 : HasWorth || hasEnd ? Score : Score + Edge;
            var worth = !HasWorth ? 0 : hasEnd ? Worth : Worth + Edge;
            var end = HasEndOfItsOwn ? AnyEnd : HasButtons ? Button : 0;
            var tracks = new List<string> { $"[bubble] {Rem(bubble)} [picture] {Rem(Picture)} [who] minmax(5rem,1fr)" };
            var life = (HasTrails ? Line : 0) + (NamesMixes ? NameOfAMix : 0);
            tracks.AddRange(OfColumns(bubble + Picture + Name + life + score + worth + end));
            if (HasTrails) tracks.Add($"[trail] {Rem(Line)}");
            if (NamesMixes) tracks.Add($"[of] {Rem(NameOfAMix)}");
            tracks.Add($"[score] {Rem(score)}");
            if (HasWorth) tracks.Add($"[value] {Rem(worth)}");
            if (hasEnd) tracks.Add(HasEndOfItsOwn ? "[end] auto" : $"[end] {Rem(end)}");
            if (!HasWorth || !hasEnd) tracks.Add($"[{string.Join(' ', new[] { HasWorth ? null : "value", hasEnd ? null : "end" }.OfType<string>())}]");
            return string.Join(' ', tracks);
        }
    }

    private string[] OfColumns(double taken)
    {
        var tracks = new string[Columns.Count];
        foreach (var (column, at) in Columns.Select((column, at) => (column, at)).OrderByDescending(StaysAsLongAs))
        {
            var wide = column.Number ? Figures : Words;
            taken += wide;
            tracks[at] = column == Sorted ? $"minmax(3rem,{Rem(wide)})" : $"clamp(0rem,(100cqi - {Rem(taken)})*999,{Rem(wide)})";
        }

        return tracks;
    }

    private int StaysAsLongAs((Column<ChartItem> Column, int At) each) => each.Column == Sorted ? int.MaxValue : each.Column.Drop > 0 ? each.Column.Drop : Last - each.At;

    private static string Rem(double width) => width.ToString("0.###", CultureInfo.InvariantCulture) + "rem";
}

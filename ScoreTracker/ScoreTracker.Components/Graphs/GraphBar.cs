using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

[Says("One bar of a `BarGraph`.")]
public sealed record GraphBar(
    [property: Says("The words under it, or in front of it. Those that don’t fit are left out. Lying down, a bar without any belongs to the one above it.")] string Label,
    [property: Says("Below zero goes the other way.")] double Amount = 0,
    [property: Says("A color’s key: `grade-sss`, `plate-mg`, or `graph-quiet` for what isn’t yours. `chart-doubles` draws two bars as well. Of two bars to a name, the quiet one is thin.")] string Color = "mix-primary")
{
    [Says("What it’s called in the numbers and read aloud: “Level 21”, “#1 Odin D23”. Without it, its label.")]
    public string? Name { get; init; }

    [Says("Where it begins, for a span. Spans of one name that don’t overlap stand in one row, like the charts of a night.")]
    public double? Start { get; init; }

    [Says("What it’s made of, from the foot up. Their sum is on the bar. Each piece finds its words by its color, so an empty one can be left out. One below zero goes the other way: such bars lie down, with one piece to each side.")]
    public IReadOnlyList<GraphPart> Parts { get; init; } = [];

    [Says("What’s read in place of the amount: “24.5”, “57 of 73”.")]
    public string? AmountWords { get; init; }

    [Says("An open end: likely more than is known.")]
    public bool AtLeast { get; init; }

    [Says("Faint: too few people to go by, or a chart outside the fifty.")]
    public bool Off { get; init; }

    [Says("All of it is passed. It glows in the color of its last part.")]
    public bool Lamp { get; init; }

    [Says("The one that’s pressed.")]
    public bool Picked { get; init; }

    [Says("A plate, a bubble or a face. It brings its own mix.")]
    public RenderFragment? Picture { get; init; }

    [Says("Where a press goes.")]
    public string? Href { get; init; }

    internal IReadOnlyList<GraphPart> Pieces => Parts.Count > 0 ? Parts : [new GraphPart(Amount, Color)];

    internal double Sum => Pieces.Sum(piece => piece.Amount);

    internal GraphPart? Under => Pieces.FirstOrDefault(piece => piece.Amount < 0);

    internal GraphPart? Over => Pieces.FirstOrDefault(piece => piece.Amount > 0);

    internal string LastColor => Parts.LastOrDefault(part => part.Amount > 0)?.Color ?? Color;

    internal bool IsDouble => Parts.Count == 0 && Color == GraphPart.Doubles;

    internal double AmountIn(string color) => Pieces.Where(piece => piece.Ink == color).Sum(piece => Math.Abs(piece.Amount));
}

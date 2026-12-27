namespace ScoreTracker.Components;

[Says("One line of a `LineGraph`.")]
public sealed record GraphLine(
    [property: Says("Its words in the key and its head in the table.")] string Name,
    [property: Says("One for each step of the X axis, and a null where nobody knows. A band has two, the lower first.")] IReadOnlyList<double?> Points,
    [property: Says("`Line`, `Step`, `Area`, `Band` or `Dashed`.")] LineLook Look = LineLook.Line,
    [property: Says("A color’s key: `chart-singles`, `chart-doubles`, `mix-ink`.")] string Color = "mix-primary");

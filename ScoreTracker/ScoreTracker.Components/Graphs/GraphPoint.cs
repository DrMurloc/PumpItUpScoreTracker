namespace ScoreTracker.Components;

[Says("One point by itself.")]
public sealed record GraphPoint(
    [property: Says("How far along the X axis: level 22.3. Among days or words it’s the step, counted from 0.")] double X,
    [property: Says("How high.")] double Y);

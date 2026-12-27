namespace ScoreTracker.Components;

[Says("What was switched, in one go.")]
public sealed record SwitchedLines([property: Says("The `Id` of each line. One press is one, a pull is as many as it left changed.")] IReadOnlyList<string> Ids, [property: Says("On, or off. All of them went the same way.")] bool On);

namespace ScoreTracker.Components;

[Says("All a field shows for one question. The words come in the reader’s language.")]
public sealed record FilterHelp([property: Says("The text it’s all about. Where `Writes` is there, it’s the text after that.")] string Text, [property: Says("The same in colors: joined, it’s `Text` again.")] IReadOnlyList<FilterPiece> Pieces)
{
    [Says("What closes what’s still open: `')`. It stands faintly behind the last letter.")]
    public string Ahead { get; init; } = "";

    [Says("What the field writes by itself. After `Run` it’s the filter as it’s kept, or the caret where it has to go on.")]
    public FilterText? Writes { get; init; }

    [Says("The finished part.")]
    public string Whole { get; init; } = "";

    [Says("Whether that’s all of it. Only then does it run, and the number isn’t dimmed.")]
    public bool IsWhole { get; init; }

    [Says("How many charts the finished part finds.")]
    public int Count { get; init; }

    [Says("The finished part in plain words.")]
    public IReadOnlyList<FilterWord> Words { get; init; } = [];

    [Says("What’s wrong.")]
    public FilterProblem? Wrong { get; init; }

    [Says("What may surprise.")]
    public FilterNote? Note { get; init; }

    [Says("`and` and `or`, once it’s finished as it stands.")]
    public IReadOnlyList<FilterOffer> Next { get; init; } = [];

    [Says("What fits at the caret. None while nobody is in the field.")]
    public FilterOffers? List { get; init; }

    [Says("The list of all fields, asked for with `Search`.")]
    public FilterFacts? Facts { get; init; }

    [Says("A filter to try, for an empty field.")]
    public string? Example { get; init; }
}

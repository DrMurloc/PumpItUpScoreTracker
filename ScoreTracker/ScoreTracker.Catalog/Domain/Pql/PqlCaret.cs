namespace ScoreTracker.Catalog.Domain.Pql;

internal enum PqlCaretAt
{
    AField,
    AWord,
    ASign,
    BehindAFieldInLetters,
    AValue,
    AList,
    Next,
    NextInLetters,
    BehindAnUnknownName
}

internal readonly record struct PqlLead(bool IsNot, int From, int To);

internal sealed record PqlCaret(PqlCaretAt At, int From)
{
    public int Caret { get; init; }

    public int To { get; init; }

    public string Typed { get; init; } = "";

    public int Start { get; init; }

    public int Own { get; init; }

    public PqlLead? Lead { get; init; }

    public int Depth { get; init; }

    public PqlField? Field { get; init; }

    public PqlOp Op { get; init; }

    public PqlPlace SignPlace { get; init; }

    public PqlValue? First { get; init; }

    public bool IsAtTheFirstEnd { get; init; }

    public bool IsAtTheSecondEnd { get; init; }

    public int? Open { get; init; }

    public bool IsClosed { get; init; }

    public bool IsWhole { get; init; }

    public bool IsCut { get; init; }

    public PqlPlace Name { get; init; }

    public bool StartsACondition => At is PqlCaretAt.AField or PqlCaretAt.AWord;
}

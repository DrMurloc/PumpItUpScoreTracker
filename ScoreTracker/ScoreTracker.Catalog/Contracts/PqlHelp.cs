using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Contracts;

public enum PqlWish
{
    WhatFits,
    WhatComesNext,
    List,
    Charts
}

public enum PqlInk
{
    Space,
    Field,
    Sign,
    Value,
    Level,
    Joiner,
    Bracket,
    Unknown
}

[ExcludeFromCodeCoverage]
public sealed record PqlReadersWord(string Field, string Name, string Holds);

[ExcludeFromCodeCoverage]
public sealed record PqlHelpPlace(int From, int To);

[ExcludeFromCodeCoverage]
public sealed record PqlHelpPiece(string Text, PqlInk Ink, ChartTypeCategory? Side = null);

[ExcludeFromCodeCoverage]
public sealed record PqlHelp(string Text, IReadOnlyList<PqlHelpPiece> Pieces)
{
    public int? WrittenCaret { get; init; }

    public string Ahead { get; init; } = "";

    public string Whole { get; init; } = "";

    public bool IsWhole { get; init; }

    public int Count { get; init; }

    public string LeftOut { get; init; } = "";

    public bool MayGoOn { get; init; }

    public IReadOnlyList<PqlHelpLevel> Levels { get; init; } = [];

    public IReadOnlyList<PqlHelpCondition> Conditions { get; init; } = [];

    public PqlHelpProblem? Wrong { get; init; }

    public PqlHelpSurprise? Surprise { get; init; }

    public IReadOnlyList<PqlHelpOffer> Next { get; init; } = [];

    public PqlHelpOffers? List { get; init; }

    public int AllFields { get; init; }

    public PqlHelpFields? Fields { get; init; }

    public string? Example { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record PqlHelpLevel(FilterLevel Level, int Charts, int WhateverTheLevel, bool IsNamed);

[ExcludeFromCodeCoverage]
public sealed record PqlHelpProblem(IReadOnlyList<PqlHelpPlace> At, PqlHelpLine Says, int More,
    IReadOnlyList<PqlHelpMend> Mends);

[ExcludeFromCodeCoverage]
public sealed record PqlHelpSurprise(PqlHelpLine Says, IReadOnlyList<PqlHelpMend> Mends);

public enum PqlMendWords
{
    Itself,
    TakeItOut,
    Without
}

[ExcludeFromCodeCoverage]
public sealed record PqlHelpMend(PqlMendWords Words, string Pql, string Text, int? Count);

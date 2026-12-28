using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Contracts;

public enum PqlShape
{
    Fields,
    Rows,
    Signs,
    Chips,
    Levels
}

public enum PqlOfferKind
{
    Field,
    Condition,
    Ready,
    Sign,
    Answer,
    Value,
    Joiner,
    AnotherNumber,
    AnotherLength,
    AllFields,
    Guide
}

public enum PqlThen
{
    GoesOn,
    IsDone,
    Stays
}

[ExcludeFromCodeCoverage]
public sealed record PqlHelpOffers(PqlShape Shape, IReadOnlyList<PqlHelpGroup> Groups)
{
    public PqlHelpLine? Head { get; init; }

    public PqlHelpLine? Hint { get; init; }

    public string? Lit { get; init; }

    public IReadOnlyList<PqlHelpPlace> Parts { get; init; } = [];

    public PqlHelpPlace? Part { get; init; }

    public PqlHelpMend? Without { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record PqlHelpGroup(PqlHelpLine? Title, IReadOnlyList<PqlHelpOffer> Offers);

[ExcludeFromCodeCoverage]
public sealed record PqlHelpOffer(string Id, PqlOfferKind Kind, string Main)
{
    public PqlHelpPlace? Typed { get; init; }

    public string? Field { get; init; }

    public string? Sample { get; init; }

    public PqlHelpLine? Says { get; init; }

    public IReadOnlyList<PqlMeaning> Means { get; init; } = [];

    public PqlFound? Found { get; init; }

    public int? Count { get; init; }

    public bool LeadsNowhere { get; init; }

    public bool? IsTicked { get; init; }

    public ChartTypeCategory? Side { get; init; }

    public bool IsWholeSide { get; init; }

    public Song? Song { get; init; }

    public (int Column, int Row)? Place { get; init; }

    public string? Text { get; init; }

    public int Caret { get; init; }

    public PqlThen Then { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record PqlFound(string Word, PqlHelpPlace? Typed);

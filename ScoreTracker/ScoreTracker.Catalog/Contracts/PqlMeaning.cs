namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PqlHelpCondition(string Text, PqlMeaning Means, string Without, int CountWithout)
{
    public FilterPart? SaidIn { get; init; }

    public bool IsAQuickFilter { get; init; }
}

[ExcludeFromCodeCoverage]
public abstract record PqlMeaning
{
    public bool IsAboutLevels => this switch
    {
        PqlAsks asks => asks.Field == "level",
        PqlTurnedRound turned => turned.Of.IsAboutLevels,
        PqlJoined joined => joined.All.All(one => one.IsAboutLevels),
        _ => false
    };
}

[ExcludeFromCodeCoverage]
public sealed record PqlAsks(string Field, string Sign, IReadOnlyList<PqlAsked> Values) : PqlMeaning;

[ExcludeFromCodeCoverage]
public sealed record PqlTurnedRound(PqlMeaning Of) : PqlMeaning;

[ExcludeFromCodeCoverage]
public sealed record PqlJoined(IReadOnlyList<PqlMeaning> All, IReadOnlyList<bool> WithAnd) : PqlMeaning;

[ExcludeFromCodeCoverage]
public sealed record PqlAsked(PqlAskedEnd? First, PqlAskedEnd? Last = null);

[ExcludeFromCodeCoverage]
public sealed record PqlAskedEnd(string Text, decimal? Number = null);

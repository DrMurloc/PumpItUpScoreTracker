namespace ScoreTracker.Catalog.Contracts;

public enum PqlFieldGroup
{
    Chart,
    Mixes,
    Song,
    HowHard,
    You
}

[ExcludeFromCodeCoverage]
public sealed record PqlHelpFields(int Count, int All, IReadOnlyList<PqlHelpField> Fields, int MoreOnceSignedIn);

[ExcludeFromCodeCoverage]
public sealed record PqlHelpField(string Name, PqlFieldGroup Group, string Sample, int Lacking)
{
    public string? Why { get; init; }

    public PqlHelpInside? Inside { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record PqlHelpInside(int Has, int Of, PqlHelpExample? Example, IReadOnlyList<string> FoundAs,
    PqlHelpOffers Signs, PqlHelpOffers? Values)
{
    public string? IsEnough { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record PqlHelpExample(string Song, IReadOnlyList<string> Levels, PqlMeaning? Means);

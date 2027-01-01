namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public abstract record ListPage(int Count, int Number)
{
    public string Filter { get; init; } = "";

    public string WrittenFilter { get; init; } = "";

    public bool HasOtherQuickFiltersOn { get; init; }

    public bool IsWhole { get; init; } = true;

    public IReadOnlyList<LeftOutOfAFilter> LeftOut { get; init; } = [];

    public IReadOnlyList<PqlHelpCondition> Conditions { get; init; } = [];

    public int? CountWithoutText { get; init; }

    public string? Meant { get; init; }

    public IReadOnlyDictionary<Listed, int> EachList { get; init; } = new Dictionary<Listed, int>();
}

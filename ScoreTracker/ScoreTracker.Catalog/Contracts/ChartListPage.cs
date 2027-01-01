using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ChartListPage(IReadOnlyList<ChartSearchResult> Charts, int Count, int Number) : ListPage(Count, Number)
{
    public int CountBeforeExceed { get; init; }

    public IReadOnlyList<ChartListQuickFilter> QuickFilters { get; init; } = [];

    public IReadOnlyList<Guid> Ids { get; init; } = [];

    public IReadOnlyCollection<string> KnownFields { get; init; } = [];
}

public enum QuickFilterKind
{
    New,
    Uprated,
    Downrated,
    NotPassed,
    Passed
}

[ExcludeFromCodeCoverage]
public sealed record ChartListQuickFilter(QuickFilterKind Kind, string Filter, bool IsOn, int Count,
    IReadOnlyList<Song> Songs)
{
    public string? Version { get; init; }

    public MixEnum? MixBefore { get; init; }
}

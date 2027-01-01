using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record FoundCharts(IReadOnlyList<Chart>? Charts, IReadOnlyList<FilterLevel>? Levels, string? Filter,
    FilterMistake? Mistake)
{
    public IReadOnlyList<LeftOutOfAFilter> LeftOut { get; init; } = [];

    public static FoundCharts Refused(FilterMistake mistake)
    {
        return new FoundCharts(null, null, null, mistake);
    }
}

[ExcludeFromCodeCoverage]
public sealed record FilterLevel(ChartTypeCategory Side, int Number);

[ExcludeFromCodeCoverage]
public sealed record LeftOutOfAFilter(string Field, string Condition);

[ExcludeFromCodeCoverage]
public sealed record FilterMistake(FilterMistakeKind Kind, int From, int To);

using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain;

[ExcludeFromCodeCoverage]
internal sealed record SearchTally(SearchEnd Ended, bool IsQuestion, bool IsPhone, int Count);

internal interface ISearchTallyRepository
{
    Task Increment(DateOnly day, SearchEnd ended, bool isQuestion, bool isPhone,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SearchTally>> GetTotalsSince(DateOnly day, CancellationToken cancellationToken = default);
}

using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMixNumbersQuery(IReadOnlyCollection<MixEnum> Mixes, Guid? UserId) : IQuery<MixNumbers>
{
    public string? Text { get; init; }

    public string? Filter { get; init; }
}
